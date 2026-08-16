using OpenCvSharp;
using VisionEngine.CameraCommon;

namespace VisionEngine.RealCamera;

/// <summary>
/// 基于 OpenCvSharp 的真实相机采集设备。SourcePath 可传入相机索引字符串，例如 "0"，也可传入 RTSP/视频文件地址。
/// </summary>
public sealed class RealCameraDevice : ICameraDevice
{
    private readonly CameraDeviceOptions _options;
    private readonly CameraFrameBuffer _frameBuffer;
    private readonly object _stateLock = new();
    private VideoCapture? _capture;
    private CancellationTokenSource? _captureCts;
    private Task? _captureTask;
    private long _sequence;
    private long _capturedCount;
    private long _droppedCount;
    private DateTimeOffset? _lastFrameTime;
    private DateTimeOffset? _firstFrameTime;

    public RealCameraDevice(CameraDeviceOptions options)
    {
        if (options.FrameInterval <= TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(options), "帧间隔必须大于 0。");
        }

        _options = options;
        _frameBuffer = new CameraFrameBuffer(options.RenderQueueCapacity);
    }

    public string CameraId => _options.CameraId;

    public bool IsRunning { get; private set; }

    public CameraCaptureStats Stats
    {
        get
        {
            var captured = Interlocked.Read(ref _capturedCount);
            var first = _firstFrameTime;
            var last = _lastFrameTime;
            var fps = first is null || last is null || captured <= 1
                ? 0
                : captured / Math.Max(1, (last.Value - first.Value).TotalSeconds);

            return new CameraCaptureStats(
                CameraId,
                captured,
                Interlocked.Read(ref _droppedCount) + _frameBuffer.DroppedCount,
                last,
                fps);
        }
    }

    public event EventHandler<CameraFrame>? FrameReady;

    public Task StartAsync(CancellationToken cancellationToken = default)
    {
        lock (_stateLock)
        {
            if (IsRunning)
            {
                return Task.CompletedTask;
            }

            _capture = CreateCapture(_options.SourcePath);
            if (!_capture.IsOpened())
            {
                _capture.Dispose();
                _capture = null;
                throw new InvalidOperationException($"真实相机打开失败：CameraId={CameraId}, Source={_options.SourcePath}");
            }

            _captureCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            IsRunning = true;
            _captureTask = Task.Run(() => CaptureLoopAsync(_captureCts.Token), CancellationToken.None);
        }

        return Task.CompletedTask;
    }

    public async Task StopAsync(CancellationToken cancellationToken = default)
    {
        Task? runningTask;

        lock (_stateLock)
        {
            if (!IsRunning)
            {
                return;
            }

            IsRunning = false;
            _captureCts?.Cancel();
            runningTask = _captureTask;
        }

        if (runningTask is not null)
        {
            try
            {
                await runningTask.WaitAsync(cancellationToken);
            }
            catch (OperationCanceledException)
            {
            }
        }

        _captureCts?.Dispose();
        _captureCts = null;
        _captureTask = null;
        _capture?.Release();
        _capture?.Dispose();
        _capture = null;
    }

    public Task<CameraFrame> CaptureOnceAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var capture = _capture ?? throw new InvalidOperationException("真实相机尚未启动。");
        return Task.FromResult(ReadFrame(capture));
    }

    public IAsyncEnumerable<CameraFrame> ReadBufferedFramesAsync(CancellationToken cancellationToken = default)
        => _frameBuffer.ReadAllAsync(cancellationToken);

    public async ValueTask DisposeAsync()
    {
        await StopAsync();
    }

    private async Task CaptureLoopAsync(CancellationToken cancellationToken)
    {
        var capture = _capture ?? throw new InvalidOperationException("真实相机尚未启动。");
        using var timer = new PeriodicTimer(_options.FrameInterval);

        while (!cancellationToken.IsCancellationRequested)
        {
            try
            {
                var frame = ReadFrame(capture);
                await _frameBuffer.EnqueueAsync(frame, cancellationToken);
                FrameReady?.Invoke(this, frame);
            }
            catch (InvalidOperationException)
            {
                Interlocked.Increment(ref _droppedCount);
            }

            await timer.WaitForNextTickAsync(cancellationToken);
        }
    }

    private CameraFrame ReadFrame(VideoCapture capture)
    {
        using var mat = new Mat();
        if (!capture.Read(mat) || mat.Empty())
        {
            Interlocked.Increment(ref _droppedCount);
            throw new InvalidOperationException($"真实相机读取空帧：CameraId={CameraId}");
        }

        Cv2.ImEncode(".bmp", mat, out var buffer);
        var sequence = Interlocked.Increment(ref _sequence);
        var timestamp = DateTimeOffset.Now;
        var frame = new CameraFrame(
            CameraId,
            $"{CameraId}-{sequence:D8}",
            buffer,
            mat.Width,
            mat.Height,
            timestamp,
            _options.SourcePath,
            sequence);

        _firstFrameTime ??= timestamp;
        _lastFrameTime = timestamp;
        Interlocked.Increment(ref _capturedCount);
        return frame;
    }

    private static VideoCapture CreateCapture(string source)
    {
        if (int.TryParse(source, out var cameraIndex))
        {
            return new VideoCapture(cameraIndex);
        }

        if (string.IsNullOrWhiteSpace(source))
        {
            return new VideoCapture(0);
        }

        return new VideoCapture(source);
    }
}

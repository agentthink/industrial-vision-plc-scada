using System.Collections.Concurrent;
using VisionEngine.CameraCommon;

namespace VisionEngine.VirtualCamera;

/// <summary>
/// 虚拟相机设备，按固定帧间隔循环读取 SimResource 图集，用于无硬件演示和自动上料仿真。
/// </summary>
public sealed class VirtualCameraDevice : ICameraDevice
{
    private readonly ImageCycleReader _reader;
    private readonly CameraDeviceOptions _options;
    private readonly CameraFrameBuffer _frameBuffer;
    private readonly object _stateLock = new();
    private CancellationTokenSource? _captureCts;
    private Task? _captureTask;
    private long _sequence;
    private long _capturedCount;
    private DateTimeOffset? _lastFrameTime;
    private DateTimeOffset? _firstFrameTime;

    public VirtualCameraDevice(CameraDeviceOptions options)
    {
        if (options.FrameInterval <= TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(options), "帧间隔必须大于 0。");
        }

        _options = options;
        _reader = new ImageCycleReader(options.SourcePath);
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

            return new CameraCaptureStats(CameraId, captured, _frameBuffer.DroppedCount, last, fps);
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
    }

    public Task<CameraFrame> CaptureOnceAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var frame = ReadFrame();
        return Task.FromResult(frame);
    }

    public IAsyncEnumerable<CameraFrame> ReadBufferedFramesAsync(CancellationToken cancellationToken = default)
        => _frameBuffer.ReadAllAsync(cancellationToken);

    public async ValueTask DisposeAsync()
    {
        await StopAsync();
    }

    private async Task CaptureLoopAsync(CancellationToken cancellationToken)
    {
        using var timer = new PeriodicTimer(_options.FrameInterval);

        while (!cancellationToken.IsCancellationRequested)
        {
            var frame = ReadFrame();
            await _frameBuffer.EnqueueAsync(frame, cancellationToken);
            FrameReady?.Invoke(this, frame);

            await timer.WaitForNextTickAsync(cancellationToken);
        }
    }

    private CameraFrame ReadFrame()
    {
        var sequence = Interlocked.Increment(ref _sequence);
        var frame = _reader.ReadNext(CameraId, sequence);

        _firstFrameTime ??= frame.Timestamp;
        _lastFrameTime = frame.Timestamp;
        Interlocked.Increment(ref _capturedCount);

        return frame;
    }
}

/// <summary>
/// 2~4 路虚拟相机并行调度器。每路相机独立后台任务采集，互不阻塞。
/// </summary>
public sealed class VirtualCameraParallelScheduler : IAsyncDisposable
{
    private readonly ConcurrentDictionary<string, VirtualCameraDevice> _devices = new();
    private readonly LatestFrameStore _latestFrameStore = new();

    public IReadOnlyCollection<VirtualCameraDevice> Devices => _devices.Values.ToArray();

    public VirtualCameraParallelScheduler(IEnumerable<CameraDeviceOptions> options)
    {
        var optionList = options.ToArray();
        if (optionList.Length is < 2 or > 4)
        {
            throw new ArgumentOutOfRangeException(nameof(options), "虚拟相机并行调度要求 2 到 4 路相机。");
        }

        foreach (var option in optionList)
        {
            var device = new VirtualCameraDevice(option);
            device.FrameReady += (_, frame) => _latestFrameStore.Update(frame);

            if (!_devices.TryAdd(device.CameraId, device))
            {
                throw new ArgumentException($"虚拟相机编号重复：{device.CameraId}", nameof(options));
            }
        }
    }

    public async Task StartAllAsync(CancellationToken cancellationToken = default)
    {
        await Task.WhenAll(_devices.Values.Select(device => device.StartAsync(cancellationToken)));
    }

    public async Task StopAllAsync(CancellationToken cancellationToken = default)
    {
        await Task.WhenAll(_devices.Values.Select(device => device.StopAsync(cancellationToken)));
    }

    public MultiCameraSyncResult SnapshotSync()
    {
        var frames = _latestFrameStore.Snapshot();
        var dropped = _devices.ToDictionary(x => x.Key, x => x.Value.Stats.DroppedCount);
        return CameraSynchronization.Align(frames, dropped);
    }

    public async ValueTask DisposeAsync()
    {
        await StopAllAsync();

        foreach (var device in _devices.Values)
        {
            await device.DisposeAsync();
        }
    }
}

using System.Collections.Concurrent;
using System.Threading.Channels;

namespace VisionEngine.CameraCommon;

/// <summary>
/// 相机运行模式，用于在真实相机和虚拟相机之间统一切换。
/// </summary>
public enum CameraRunMode
{
    Virtual,
    Real
}

/// <summary>
/// 单帧图像数据，真实相机和虚拟相机统一使用该模型向上层输出。
/// </summary>
public sealed record CameraFrame(
    string CameraId,
    string FrameId,
    byte[] Data,
    int Width,
    int Height,
    DateTimeOffset Timestamp,
    string SourcePath = "",
    long Sequence = 0);

/// <summary>
/// 相机采集状态统计，用于界面展示帧率、丢帧和最后采集时间。
/// </summary>
public sealed record CameraCaptureStats(
    string CameraId,
    long CapturedCount,
    long DroppedCount,
    DateTimeOffset? LastFrameTime,
    double EstimatedFps);

/// <summary>
/// 相机启动参数，FrameInterval 控制虚拟相机轮播速度和真实相机取图节拍。
/// </summary>
public sealed record CameraDeviceOptions(
    string CameraId,
    TimeSpan FrameInterval,
    string SourcePath = "",
    int RenderQueueCapacity = 3,
    int TriggerToleranceMilliseconds = 30);

/// <summary>
/// 多相机同步采集结果，Frames 按相机编号返回，TimestampSkew 用于判断时间戳是否对齐。
/// </summary>
public sealed record MultiCameraSyncResult(
    IReadOnlyDictionary<string, CameraFrame> Frames,
    TimeSpan TimestampSkew,
    IReadOnlyDictionary<string, long> DroppedCounts);

/// <summary>
/// 统一相机设备接口，上层业务只依赖该接口，不直接区分真实相机或虚拟相机。
/// </summary>
public interface ICameraDevice : IAsyncDisposable
{
    string CameraId { get; }

    bool IsRunning { get; }

    CameraCaptureStats Stats { get; }

    event EventHandler<CameraFrame>? FrameReady;

    Task StartAsync(CancellationToken cancellationToken = default);

    Task StopAsync(CancellationToken cancellationToken = default);

    Task<CameraFrame> CaptureOnceAsync(CancellationToken cancellationToken = default);
}

/// <summary>
/// UI 渲染回调调度器。构造时传入 UI 线程 SynchronizationContext，即可把后台采集帧安全投递到 UI 线程。
/// WPF 可在窗口加载后传入 SynchronizationContext.Current；WinForms 同理。
/// </summary>
public sealed class CameraAsyncCallback
{
    private readonly SynchronizationContext? _uiContext;
    private readonly Action<CameraFrame> _renderAction;
    private readonly Action<Exception>? _errorAction;

    public CameraAsyncCallback(
        Action<CameraFrame> renderAction,
        SynchronizationContext? uiContext = null,
        Action<Exception>? errorAction = null)
    {
        _renderAction = renderAction ?? throw new ArgumentNullException(nameof(renderAction));
        _uiContext = uiContext;
        _errorAction = errorAction;
    }

    public void PostFrame(CameraFrame frame)
    {
        if (_uiContext is null)
        {
            SafeRender(frame);
            return;
        }

        _uiContext.Post(static state =>
        {
            var payload = (RenderPayload)state!;
            payload.Owner.SafeRender(payload.Frame);
        }, new RenderPayload(this, frame));
    }

    private void SafeRender(CameraFrame frame)
    {
        try
        {
            _renderAction(frame);
        }
        catch (Exception ex)
        {
            _errorAction?.Invoke(ex);
        }
    }

    private sealed record RenderPayload(CameraAsyncCallback Owner, CameraFrame Frame);
}

/// <summary>
/// 有界帧缓存队列，采集线程写入、UI 线程读取；队列满时丢弃最旧帧，避免界面渲染慢导致采集阻塞。
/// </summary>
public sealed class CameraFrameBuffer
{
    private readonly Channel<CameraFrame> _channel;
    private long _droppedCount;

    public CameraFrameBuffer(int capacity)
    {
        if (capacity <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(capacity), "帧缓存容量必须大于 0。");
        }

        _channel = Channel.CreateBounded<CameraFrame>(new BoundedChannelOptions(capacity)
        {
            FullMode = BoundedChannelFullMode.DropOldest,
            SingleReader = false,
            SingleWriter = false
        });
    }

    public long DroppedCount => Interlocked.Read(ref _droppedCount);

    public async ValueTask EnqueueAsync(CameraFrame frame, CancellationToken cancellationToken = default)
    {
        if (!_channel.Writer.TryWrite(frame))
        {
            Interlocked.Increment(ref _droppedCount);
            await _channel.Writer.WriteAsync(frame, cancellationToken);
        }
    }

    public IAsyncEnumerable<CameraFrame> ReadAllAsync(CancellationToken cancellationToken = default)
        => _channel.Reader.ReadAllAsync(cancellationToken);
}

/// <summary>
/// 多相机同步工具，根据多路相机的最近帧时间戳计算最大偏差。
/// </summary>
public static class CameraSynchronization
{
    public static MultiCameraSyncResult Align(IReadOnlyDictionary<string, CameraFrame> frames, IReadOnlyDictionary<string, long> droppedCounts)
    {
        if (frames.Count == 0)
        {
            return new MultiCameraSyncResult(frames, TimeSpan.Zero, droppedCounts);
        }

        var min = frames.Values.Min(x => x.Timestamp);
        var max = frames.Values.Max(x => x.Timestamp);
        return new MultiCameraSyncResult(frames, max - min, droppedCounts);
    }
}

/// <summary>
/// 线程安全的最近帧缓存，供多相机同步触发时按相机编号读取最后一帧。
/// </summary>
public sealed class LatestFrameStore
{
    private readonly ConcurrentDictionary<string, CameraFrame> _frames = new();

    public void Update(CameraFrame frame)
        => _frames[frame.CameraId] = frame;

    public IReadOnlyDictionary<string, CameraFrame> Snapshot()
        => _frames.ToDictionary(x => x.Key, x => x.Value);
}

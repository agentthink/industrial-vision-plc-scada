namespace VisionPLC.CommonCore.Drivers.VisionCaptureDriver;

/// <summary>
/// 图像帧基础模型，兼容真实相机、虚拟相机和离线图集。
/// </summary>
public sealed record ImageFrame(
    string FrameId,
    byte[] Data,
    int Width,
    int Height,
    DateTimeOffset Timestamp,
    string Source = "");

/// <summary>
/// 视觉采集驱动接口。
/// </summary>
public interface IVisionCaptureDriver : IAsyncDisposable
{
    bool IsOpened { get; }

    Task OpenAsync(CancellationToken cancellationToken = default);

    Task<ImageFrame> CaptureAsync(CancellationToken cancellationToken = default);
}

/// <summary>
/// 虚拟相机驱动，按顺序循环输出内存图像帧。
/// </summary>
public sealed class VirtualCameraDriver : IVisionCaptureDriver
{
    private readonly IReadOnlyList<ImageFrame> _frames;
    private int _index;

    public VirtualCameraDriver(IEnumerable<ImageFrame> frames)
    {
        _frames = frames.ToArray();
        if (_frames.Count == 0)
        {
            throw new ArgumentException("虚拟相机至少需要一帧图像。", nameof(frames));
        }
    }

    public bool IsOpened { get; private set; }

    public Task OpenAsync(CancellationToken cancellationToken = default)
    {
        IsOpened = true;
        return Task.CompletedTask;
    }

    public Task<ImageFrame> CaptureAsync(CancellationToken cancellationToken = default)
    {
        if (!IsOpened)
        {
            throw new InvalidOperationException("虚拟相机尚未打开。");
        }

        var frame = _frames[_index];
        _index = (_index + 1) % _frames.Count;
        return Task.FromResult(frame);
    }

    public ValueTask DisposeAsync()
    {
        IsOpened = false;
        return ValueTask.CompletedTask;
    }
}

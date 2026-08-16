using System.Collections.Concurrent;
using VisionEngine.CameraCommon;
using VisionEngine.RealCamera;
using VisionEngine.VirtualCamera;

namespace VisionEngine;

/// <summary>
/// 相机管理器，负责按工厂模式创建真实/虚拟相机，并向上层提供统一采集接口。
/// </summary>
public sealed class CameraManager : IAsyncDisposable
{
    private readonly ConcurrentDictionary<string, ICameraDevice> _devices = new();
    private readonly LatestFrameStore _latestFrameStore = new();

    public IReadOnlyCollection<ICameraDevice> Devices => _devices.Values.ToArray();

    public ICameraDevice CreateCamera(CameraRunMode mode, CameraDeviceOptions options)
    {
        ICameraDevice device = mode switch
        {
            CameraRunMode.Virtual => new VirtualCameraDevice(options),
            CameraRunMode.Real => new RealCameraDevice(options),
            _ => throw new ArgumentOutOfRangeException(nameof(mode), mode, "未知相机运行模式。")
        };

        Register(device);
        return device;
    }

    public void Register(ICameraDevice device)
    {
        if (!_devices.TryAdd(device.CameraId, device))
        {
            throw new ArgumentException($"相机编号重复：{device.CameraId}", nameof(device));
        }

        device.FrameReady += (_, frame) => _latestFrameStore.Update(frame);
    }

    public bool TryGetCamera(string cameraId, out ICameraDevice? device)
        => _devices.TryGetValue(cameraId, out device);

    public async Task StartCameraAsync(string cameraId, CancellationToken cancellationToken = default)
    {
        var device = GetRequiredCamera(cameraId);
        await device.StartAsync(cancellationToken);
    }

    public async Task StopCameraAsync(string cameraId, CancellationToken cancellationToken = default)
    {
        var device = GetRequiredCamera(cameraId);
        await device.StopAsync(cancellationToken);
    }

    public async Task StartAllAsync(CancellationToken cancellationToken = default)
    {
        await Task.WhenAll(_devices.Values.Select(device => device.StartAsync(cancellationToken)));
    }

    public async Task StopAllAsync(CancellationToken cancellationToken = default)
    {
        await Task.WhenAll(_devices.Values.Select(device => device.StopAsync(cancellationToken)));
    }

    public Task<CameraFrame> CaptureOnceAsync(string cameraId, CancellationToken cancellationToken = default)
    {
        var device = GetRequiredCamera(cameraId);
        return device.CaptureOnceAsync(cancellationToken);
    }

    public async Task<MultiCameraSyncResult> CaptureSynchronizedAsync(
        IReadOnlyCollection<string> cameraIds,
        CancellationToken cancellationToken = default)
    {
        if (cameraIds.Count == 0)
        {
            throw new ArgumentException("同步采集至少需要一路相机。", nameof(cameraIds));
        }

        var devices = cameraIds.Select(GetRequiredCamera).ToArray();
        var frames = await Task.WhenAll(devices.Select(device => device.CaptureOnceAsync(cancellationToken)));
        var frameMap = frames.ToDictionary(frame => frame.CameraId, frame => frame);
        var droppedMap = devices.ToDictionary(device => device.CameraId, device => device.Stats.DroppedCount);

        return CameraSynchronization.Align(frameMap, droppedMap);
    }

    public MultiCameraSyncResult SnapshotLatestFrames()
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

        _devices.Clear();
    }

    private ICameraDevice GetRequiredCamera(string cameraId)
    {
        if (_devices.TryGetValue(cameraId, out var device))
        {
            return device;
        }

        throw new KeyNotFoundException($"未找到相机：{cameraId}");
    }
}

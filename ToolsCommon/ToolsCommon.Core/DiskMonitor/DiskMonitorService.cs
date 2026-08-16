using ToolsCommon.Core.LogManage;

namespace ToolsCommon.Core.DiskMonitor;

public sealed record DiskMonitorOptions(string DriveName, long WarningThresholdBytes, TimeSpan PollInterval);

public sealed record DiskSpaceSnapshot(
    string DriveName,
    long TotalBytes,
    long FreeBytes,
    bool IsBelowThreshold,
    DateTimeOffset CapturedAt);

public interface IDiskSpaceProvider
{
    DiskSpaceSnapshot GetSnapshot(DiskMonitorOptions options);
}

public sealed class DriveInfoDiskSpaceProvider : IDiskSpaceProvider
{
    public DiskSpaceSnapshot GetSnapshot(DiskMonitorOptions options)
    {
        var drive = new DriveInfo(options.DriveName);
        return new DiskSpaceSnapshot(
            drive.Name,
            drive.TotalSize,
            drive.AvailableFreeSpace,
            drive.AvailableFreeSpace < options.WarningThresholdBytes,
            DateTimeOffset.Now);
    }
}

public sealed class ConfigurableDiskSpaceProvider : IDiskSpaceProvider
{
    private long _freeBytes;

    public ConfigurableDiskSpaceProvider(long totalBytes, long freeBytes)
    {
        TotalBytes = totalBytes;
        _freeBytes = freeBytes;
    }

    public long TotalBytes { get; }

    public void SetFreeBytes(long value) => _freeBytes = value;

    public DiskSpaceSnapshot GetSnapshot(DiskMonitorOptions options)
        => new(options.DriveName, TotalBytes, _freeBytes, _freeBytes < options.WarningThresholdBytes, DateTimeOffset.Now);
}

public sealed class DiskMonitorService : IDisposable
{
    private readonly DiskMonitorOptions _options;
    private readonly IDiskSpaceProvider _provider;
    private Timer? _timer;

    public DiskMonitorService(DiskMonitorOptions options, IDiskSpaceProvider? provider = null)
    {
        _options = options;
        _provider = provider ?? new DriveInfoDiskSpaceProvider();
    }

    public event EventHandler<DiskSpaceSnapshot>? SnapshotChanged;

    public event EventHandler<DiskSpaceSnapshot>? WarningRaised;

    public bool BlockNgImageWrite { get; private set; }

    public DiskSpaceSnapshot CheckOnce()
    {
        var snapshot = _provider.GetSnapshot(_options);
        BlockNgImageWrite = snapshot.IsBelowThreshold;
        SnapshotChanged?.Invoke(this, snapshot);

        if (snapshot.IsBelowThreshold)
        {
            GlobalLog.Warning($"Disk space below threshold. drive={snapshot.DriveName}; free={snapshot.FreeBytes}; threshold={_options.WarningThresholdBytes}");
            WarningRaised?.Invoke(this, snapshot);
        }
        else
        {
            GlobalLog.Info($"Disk space normal. drive={snapshot.DriveName}; free={snapshot.FreeBytes}");
        }

        return snapshot;
    }

    public bool CanWriteNgImage() => !BlockNgImageWrite;

    public void Start()
    {
        _timer = new Timer(_ => CheckOnce(), null, TimeSpan.Zero, _options.PollInterval);
    }

    public void Stop()
    {
        _timer?.Dispose();
        _timer = null;
    }

    public void Dispose() => Stop();
}

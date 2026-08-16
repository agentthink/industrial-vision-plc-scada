using System.Collections.Concurrent;

namespace VisionEngine.Service;

/// <summary>
/// 日志等级。
/// </summary>
public enum VisionLogLevel
{
    Debug,
    Info,
    Warn,
    Error,
    Fatal
}

/// <summary>
/// 磁盘状态快照。
/// </summary>
public sealed record DiskUsageSnapshot(
    string DriveName,
    long TotalBytes,
    long FreeBytes,
    double UsedPercent,
    DateTimeOffset Timestamp)
{
    public bool IsWarning(double thresholdPercent) => UsedPercent >= thresholdPercent;
}

/// <summary>
/// 磁盘监控配置。
/// </summary>
public sealed record DiskMonitorOptions(
    string PathToMonitor,
    double WarningUsedPercent = 85,
    TimeSpan? MonitorInterval = null);

/// <summary>
/// 磁盘告警事件。
/// </summary>
public sealed class DiskUsageWarningEventArgs : EventArgs
{
    public DiskUsageWarningEventArgs(DiskUsageSnapshot snapshot, double thresholdPercent)
    {
        Snapshot = snapshot;
        ThresholdPercent = thresholdPercent;
    }

    public DiskUsageSnapshot Snapshot { get; }

    public double ThresholdPercent { get; }
}

/// <summary>
/// 简单分级文件日志，按日期落盘，线程安全。
/// </summary>
public sealed class VisionFileLogger : IDisposable
{
    private readonly string _logDirectory;
    private readonly ConcurrentDictionary<string, SemaphoreSlim> _locks = new(StringComparer.OrdinalIgnoreCase);
    private bool _disposed;

    public VisionFileLogger(string logDirectory)
    {
        if (string.IsNullOrWhiteSpace(logDirectory))
        {
            throw new ArgumentException("日志目录不能为空。", nameof(logDirectory));
        }

        _logDirectory = logDirectory;
        Directory.CreateDirectory(_logDirectory);
    }

    public Task DebugAsync(string message, Exception? exception = null, CancellationToken cancellationToken = default)
        => WriteAsync(VisionLogLevel.Debug, message, exception, cancellationToken);

    public Task InfoAsync(string message, Exception? exception = null, CancellationToken cancellationToken = default)
        => WriteAsync(VisionLogLevel.Info, message, exception, cancellationToken);

    public Task WarnAsync(string message, Exception? exception = null, CancellationToken cancellationToken = default)
        => WriteAsync(VisionLogLevel.Warn, message, exception, cancellationToken);

    public Task ErrorAsync(string message, Exception? exception = null, CancellationToken cancellationToken = default)
        => WriteAsync(VisionLogLevel.Error, message, exception, cancellationToken);

    public Task FatalAsync(string message, Exception? exception = null, CancellationToken cancellationToken = default)
        => WriteAsync(VisionLogLevel.Fatal, message, exception, cancellationToken);

    public async Task WriteAsync(VisionLogLevel level, string message, Exception? exception = null, CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        var filePath = Path.Combine(_logDirectory, $"{DateTimeOffset.Now:yyyyMMdd}_{level}.log");
        var fileLock = _locks.GetOrAdd(filePath, _ => new SemaphoreSlim(1, 1));
        var content = Format(level, message, exception);

        await fileLock.WaitAsync(cancellationToken);
        try
        {
            await File.AppendAllTextAsync(filePath, content, cancellationToken);
        }
        finally
        {
            fileLock.Release();
        }
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        foreach (var item in _locks.Values)
        {
            item.Dispose();
        }
    }

    private static string Format(VisionLogLevel level, string message, Exception? exception)
    {
        var text = $"[{DateTimeOffset.Now:O}] [{level}] {message}";
        if (exception is not null)
        {
            text += Environment.NewLine + exception;
        }

        return text + Environment.NewLine;
    }
}

/// <summary>
/// 磁盘占用监控服务，定时检查指定路径所在磁盘容量。
/// </summary>
public sealed class DiskMonitor : IDisposable
{
    private readonly DiskMonitorOptions _options;
    private readonly VisionFileLogger? _logger;
    private Timer? _timer;
    private bool _disposed;

    public DiskMonitor(DiskMonitorOptions options, VisionFileLogger? logger = null)
    {
        _options = ValidateOptions(options);
        _logger = logger;
    }

    public event EventHandler<DiskUsageWarningEventArgs>? DiskUsageWarning;

    public DiskUsageSnapshot? LastSnapshot { get; private set; }

    public DiskUsageSnapshot CheckNow()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        var driveRoot = Path.GetPathRoot(Path.GetFullPath(_options.PathToMonitor))
            ?? throw new InvalidOperationException($"无法识别磁盘路径：{_options.PathToMonitor}");
        var drive = new DriveInfo(driveRoot);
        if (!drive.IsReady)
        {
            throw new IOException($"磁盘不可用：{driveRoot}");
        }

        var usedPercent = drive.TotalSize <= 0
            ? 0
            : (drive.TotalSize - drive.AvailableFreeSpace) * 100.0 / drive.TotalSize;

        var snapshot = new DiskUsageSnapshot(
            drive.Name,
            drive.TotalSize,
            drive.AvailableFreeSpace,
            usedPercent,
            DateTimeOffset.Now);

        LastSnapshot = snapshot;
        if (snapshot.IsWarning(_options.WarningUsedPercent))
        {
            DiskUsageWarning?.Invoke(this, new DiskUsageWarningEventArgs(snapshot, _options.WarningUsedPercent));
            _ = _logger?.WarnAsync($"磁盘占用告警：Drive={snapshot.DriveName}, Used={snapshot.UsedPercent:F2}%, Free={snapshot.FreeBytes} bytes");
        }
        else
        {
            _ = _logger?.DebugAsync($"磁盘占用正常：Drive={snapshot.DriveName}, Used={snapshot.UsedPercent:F2}%");
        }

        return snapshot;
    }

    public void Start()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        var interval = _options.MonitorInterval ?? TimeSpan.FromSeconds(30);
        _timer ??= new Timer(_ => SafeCheck(), null, TimeSpan.Zero, interval);
    }

    public void Stop()
    {
        _timer?.Dispose();
        _timer = null;
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        Stop();
        _disposed = true;
    }

    private void SafeCheck()
    {
        try
        {
            CheckNow();
        }
        catch (Exception ex)
        {
            _ = _logger?.ErrorAsync($"磁盘监控异常：{ex.Message}", ex);
        }
    }

    private static DiskMonitorOptions ValidateOptions(DiskMonitorOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        if (string.IsNullOrWhiteSpace(options.PathToMonitor))
        {
            throw new ArgumentException("磁盘监控路径不能为空。", nameof(options));
        }

        if (options.WarningUsedPercent is <= 0 or > 100)
        {
            throw new ArgumentOutOfRangeException(nameof(options), "磁盘占用告警阈值必须位于 0 到 100 之间。");
        }

        return options;
    }
}

/// <summary>
/// 全局异常处理器，统一捕获未处理异常并写入分级日志。
/// </summary>
public sealed class GlobalExceptionHandler : IDisposable
{
    private readonly VisionFileLogger _logger;
    private bool _registered;

    public GlobalExceptionHandler(VisionFileLogger logger)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public void Register()
    {
        if (_registered)
        {
            return;
        }

        AppDomain.CurrentDomain.UnhandledException += OnUnhandledException;
        TaskScheduler.UnobservedTaskException += OnUnobservedTaskException;
        _registered = true;
    }

    public void Dispose()
    {
        if (!_registered)
        {
            return;
        }

        AppDomain.CurrentDomain.UnhandledException -= OnUnhandledException;
        TaskScheduler.UnobservedTaskException -= OnUnobservedTaskException;
        _registered = false;
    }

    private void OnUnhandledException(object sender, UnhandledExceptionEventArgs e)
    {
        var exception = e.ExceptionObject as Exception;
        _ = _logger.FatalAsync($"全局未处理异常，IsTerminating={e.IsTerminating}", exception);
    }

    private void OnUnobservedTaskException(object? sender, UnobservedTaskExceptionEventArgs e)
    {
        _ = _logger.ErrorAsync("后台任务未观察异常。", e.Exception);
        e.SetObserved();
    }
}

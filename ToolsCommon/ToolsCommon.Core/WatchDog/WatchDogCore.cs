using System.Diagnostics;
using System.Text.Json;
using ToolsCommon.Core.LogManage;

namespace ToolsCommon.Core.WatchDog;

public sealed record WatchDogOptions(
    string ProcessName,
    string ExecutablePath,
    string Arguments,
    string WorkingDirectory,
    string HeartbeatFile,
    string CacheLockFile,
    TimeSpan CheckInterval,
    TimeSpan HeartbeatTimeout);

public sealed record WatchDogStatus(
    bool ProcessExists,
    bool HeartbeatTimeout,
    bool Restarted,
    string Message,
    DateTimeOffset CheckedAt);

public interface IProcessController
{
    bool IsProcessRunning(string processName);

    void StartProcess(string executablePath, string arguments, string workingDirectory);

    void KillProcess(string processName);
}

public sealed class WindowsProcessController : IProcessController
{
    public bool IsProcessRunning(string processName)
        => Process.GetProcessesByName(NormalizeProcessName(processName)).Any();

    public void StartProcess(string executablePath, string arguments, string workingDirectory)
    {
        if (!File.Exists(executablePath))
        {
            throw new FileNotFoundException($"被守护程序不存在：{executablePath}", executablePath);
        }

        var info = new ProcessStartInfo(executablePath, arguments)
        {
            WorkingDirectory = string.IsNullOrWhiteSpace(workingDirectory)
                ? Path.GetDirectoryName(executablePath) ?? AppContext.BaseDirectory
                : workingDirectory,
            UseShellExecute = true
        };

        Process.Start(info);
    }

    public void KillProcess(string processName)
    {
        foreach (var process in Process.GetProcessesByName(NormalizeProcessName(processName)))
        {
            process.Kill(entireProcessTree: true);
        }
    }

    private static string NormalizeProcessName(string processName)
    {
        var fileName = Path.GetFileName(processName);
        return fileName.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)
            ? fileName[..^4]
            : fileName;
    }
}

public sealed class InMemoryProcessController : IProcessController
{
    public bool Running { get; private set; }
    public int StartCount { get; private set; }
    public int KillCount { get; private set; }

    public bool IsProcessRunning(string processName) => Running;

    public void StartProcess(string executablePath, string arguments, string workingDirectory)
    {
        Running = true;
        StartCount++;
    }

    public void KillProcess(string processName)
    {
        Running = false;
        KillCount++;
    }
}

public sealed class HeartbeatClient
{
    private readonly string _heartbeatFile;

    public HeartbeatClient(string heartbeatFile)
    {
        _heartbeatFile = heartbeatFile;
    }

    public void Beat()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(_heartbeatFile) ?? AppContext.BaseDirectory);
        File.WriteAllText(_heartbeatFile, DateTimeOffset.Now.ToUnixTimeMilliseconds().ToString());
    }
}

public sealed class CacheLockService
{
    private readonly string _cacheLockFile;

    public CacheLockService(string cacheLockFile)
    {
        _cacheLockFile = cacheLockFile;
    }

    public void LockTemporaryData(string reason)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(_cacheLockFile) ?? AppContext.BaseDirectory);
        var payload = JsonSerializer.Serialize(new
        {
            lockedAt = DateTimeOffset.Now,
            reason
        });
        File.WriteAllText(_cacheLockFile, payload);
    }

    public bool HasLock() => File.Exists(_cacheLockFile);
}

public sealed class WatchDogService : IDisposable
{
    private readonly WatchDogOptions _options;
    private readonly IProcessController _processController;
    private readonly CacheLockService _cacheLock;
    private Timer? _timer;

    public WatchDogService(WatchDogOptions options, IProcessController? processController = null)
    {
        _options = options;
        _processController = processController ?? new WindowsProcessController();
        _cacheLock = new CacheLockService(options.CacheLockFile);
    }

    public event EventHandler<WatchDogStatus>? Checked;

    public WatchDogStatus CheckOnce()
    {
        try
        {
            var exists = _processController.IsProcessRunning(_options.ProcessName);
            var timeout = exists && IsHeartbeatTimeout();
            var restarted = false;
            var message = "进程运行正常";

            if (!exists)
            {
                _cacheLock.LockTemporaryData("Process missing before restart.");
                _processController.StartProcess(_options.ExecutablePath, _options.Arguments, _options.WorkingDirectory);
                restarted = true;
                message = "主进程不存在，已自动拉起";
                GlobalLog.Warning($"WatchDog started missing process: {_options.ProcessName}");
            }
            else if (timeout)
            {
                _cacheLock.LockTemporaryData("Heartbeat timeout before restart.");
                _processController.KillProcess(_options.ProcessName);
                _processController.StartProcess(_options.ExecutablePath, _options.Arguments, _options.WorkingDirectory);
                restarted = true;
                message = "心跳超时，已重启主进程";
                GlobalLog.Error($"WatchDog restarted frozen process: {_options.ProcessName}");
            }

            return Notify(new WatchDogStatus(exists, timeout, restarted, message, DateTimeOffset.Now));
        }
        catch (Exception ex)
        {
            GlobalLog.Error("WatchDog self exception captured.", ex);
            return Notify(new WatchDogStatus(false, false, false, $"看门狗异常：{ex.Message}", DateTimeOffset.Now));
        }
    }

    public void Start() => _timer = new Timer(_ => CheckOnce(), null, TimeSpan.Zero, _options.CheckInterval);

    public void Stop()
    {
        _timer?.Dispose();
        _timer = null;
    }

    public void Dispose() => Stop();

    private WatchDogStatus Notify(WatchDogStatus status)
    {
        Checked?.Invoke(this, status);
        return status;
    }

    private bool IsHeartbeatTimeout()
    {
        if (!File.Exists(_options.HeartbeatFile))
        {
            return true;
        }

        var lastWrite = File.GetLastWriteTimeUtc(_options.HeartbeatFile);
        return DateTime.UtcNow - lastWrite > _options.HeartbeatTimeout;
    }
}

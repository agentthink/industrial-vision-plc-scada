using System.Text.Json;
using ToolsCommon.Core.LogManage;
using ToolsCommon.Core.WatchDog;

var configPath = args.FirstOrDefault() ?? Path.Combine(AppContext.BaseDirectory, "watchdog.config.json");
if (!File.Exists(configPath))
{
    var demoRoot = @"D:\work\VisionPLC Fusion\Code\Output\Demo_Standard";
    var sample = new WatchDogConfig
    {
        ProcessName = "VisionPLC.DemoStandard.WinForms",
        ExecutablePath = Path.Combine(demoRoot, "VisionPLC.DemoStandard.WinForms.exe"),
        Arguments = "Mode=Simulation",
        WorkingDirectory = demoRoot,
        HeartbeatFile = Path.Combine(AppContext.BaseDirectory, "Runtime", "heartbeat.txt"),
        CacheLockFile = Path.Combine(AppContext.BaseDirectory, "Runtime", "cache.lock.json"),
        CheckIntervalSeconds = 3,
        HeartbeatTimeoutSeconds = 15,
        LogRoot = Path.Combine(AppContext.BaseDirectory, "Log")
    };
    Directory.CreateDirectory(Path.GetDirectoryName(configPath)!);
    File.WriteAllText(configPath, JsonSerializer.Serialize(sample, new JsonSerializerOptions { WriteIndented = true }));
    Console.WriteLine($"已生成示例配置：{configPath}");
    return;
}

var config = JsonSerializer.Deserialize<WatchDogConfig>(File.ReadAllText(configPath))!;
GlobalLog.Configure(new LogManageOptions(config.LogRoot, 30), new LogContext("看门狗", "通用工具"));

var options = new WatchDogOptions(
    config.ProcessName,
    config.ExecutablePath,
    config.Arguments,
    config.WorkingDirectory,
    config.HeartbeatFile,
    config.CacheLockFile,
    TimeSpan.FromSeconds(config.CheckIntervalSeconds),
    TimeSpan.FromSeconds(config.HeartbeatTimeoutSeconds));

using var service = new WatchDogService(options);
service.Checked += (_, status) =>
{
    Console.WriteLine($"{status.CheckedAt:yyyy-MM-dd HH:mm:ss} 进程存在={status.ProcessExists} 心跳超时={status.HeartbeatTimeout} 已重启={status.Restarted} 说明={status.Message}");
};

Console.CancelKeyPress += (_, e) =>
{
    e.Cancel = true;
    service.Stop();
};

service.Start();
Console.WriteLine("ToolsCommon 看门狗已启动。按 Ctrl+C 停止。");
Console.WriteLine($"守护进程名：{config.ProcessName}");
Console.WriteLine($"启动程序路径：{config.ExecutablePath}");
await Task.Delay(Timeout.InfiniteTimeSpan);

internal sealed class WatchDogConfig
{
    public string ProcessName { get; set; } = "";
    public string ExecutablePath { get; set; } = "";
    public string Arguments { get; set; } = "";
    public string WorkingDirectory { get; set; } = "";
    public string HeartbeatFile { get; set; } = "";
    public string CacheLockFile { get; set; } = "";
    public int CheckIntervalSeconds { get; set; } = 3;
    public int HeartbeatTimeoutSeconds { get; set; } = 15;
    public string LogRoot { get; set; } = "";
}

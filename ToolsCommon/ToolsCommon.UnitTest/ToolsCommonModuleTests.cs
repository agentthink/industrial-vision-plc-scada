using ToolsCommon.Core.DiskMonitor;
using ToolsCommon.Core.FaultSim;
using ToolsCommon.Core.LogManage;
using ToolsCommon.Core.WatchDog;

namespace ToolsCommon.UnitTest;

public sealed class ToolsCommonModuleTests
{
    [Fact]
    public void WatchDogFrozenProcessRestartAndCacheLockTest()
    {
        var root = CreateTempRoot();
        var heartbeatFile = Path.Combine(root, "heartbeat.txt");
        var cacheLockFile = Path.Combine(root, "cache.lock.json");
        File.WriteAllText(heartbeatFile, "stale-heartbeat");
        File.SetLastWriteTimeUtc(heartbeatFile, DateTime.UtcNow.AddSeconds(-30));

        ConfigureLog(root);
        var processController = new InMemoryProcessController();
        processController.StartProcess("MainApp.exe", "", root);

        var service = new WatchDogService(
            new WatchDogOptions(
                "MainApp",
                "MainApp.exe",
                "Mode=Simulation",
                root,
                heartbeatFile,
                cacheLockFile,
                TimeSpan.FromSeconds(1),
                TimeSpan.FromSeconds(3)),
            processController);

        var status = service.CheckOnce();

        Assert.True(status.ProcessExists);
        Assert.True(status.HeartbeatTimeout);
        Assert.True(status.Restarted);
        Assert.True(processController.Running);
        Assert.Equal(1, processController.KillCount);
        Assert.Equal(2, processController.StartCount);
        Assert.True(File.Exists(cacheLockFile));
        Assert.Contains("Heartbeat timeout", File.ReadAllText(cacheLockFile));
    }

    [Fact]
    public void DiskMonitorBelowThresholdRaisesWarningAndBlocksNgImageWriteTest()
    {
        var root = CreateTempRoot();
        ConfigureLog(root);
        var tenGb = 10L * 1024 * 1024 * 1024;
        var oneGb = 1L * 1024 * 1024 * 1024;
        var provider = new ConfigurableDiskSpaceProvider(totalBytes: tenGb, freeBytes: oneGb);
        var service = new DiskMonitorService(
            new DiskMonitorOptions("D:\\", WarningThresholdBytes: 2L * 1024 * 1024 * 1024, TimeSpan.FromSeconds(1)),
            provider);

        DiskSpaceSnapshot? warning = null;
        service.WarningRaised += (_, snapshot) => warning = snapshot;

        var snapshot = service.CheckOnce();

        Assert.True(snapshot.IsBelowThreshold);
        Assert.NotNull(warning);
        Assert.True(service.BlockNgImageWrite);
        Assert.False(service.CanWriteNgImage());
    }

    [Fact]
    public void FaultSimAllScenarioTriggerRecoverAlarmInterlockAndLogTest()
    {
        var root = CreateTempRoot();
        ConfigureLog(root);
        var alarm = new InMemoryAlarmPopup();
        var interlock = new InMemoryInterlockController();
        var service = new FaultSimulationService(alarm, interlock);

        foreach (var kind in Enum.GetValues<FaultScenarioKind>())
        {
            var fault = service.Trigger(kind);
            Assert.True(fault.Active);
            Assert.Contains(service.ActiveFaults, x => x.Scenario.Kind == kind);
            Assert.Contains($"STOP:{kind}", interlock.Actions);

            var recovered = service.Recover(kind);
            Assert.False(recovered.Active);
            Assert.DoesNotContain(service.ActiveFaults, x => x.Scenario.Kind == kind);
            Assert.Contains($"RESTORE:{kind}", interlock.Actions);
        }

        Assert.Equal(5, alarm.Events.Count);
        Assert.Contains(alarm.Events, x => x.Scenario.Kind == FaultScenarioKind.PlcDisconnected);
        Assert.Contains(alarm.Events, x => x.Scenario.Kind == FaultScenarioKind.DiskFull);
        Assert.Contains(alarm.Events, x => x.Scenario.Kind == FaultScenarioKind.EmergencyStop);

        var logFile = Path.Combine(root, "Log", "ToolsCommon.log");
        Assert.True(File.Exists(logFile));
        var logText = File.ReadAllText(logFile);
        Assert.Contains("Fault triggered. kind=PlcDisconnected", logText);
        Assert.Contains("operator=UNITTEST", logText);
        Assert.Contains("device=TOOLS-COMMON-TEST", logText);
    }

    private static string CreateTempRoot()
    {
        var root = Path.Combine(Path.GetTempPath(), "ToolsCommonUnitTest", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        return root;
    }

    private static void ConfigureLog(string root)
    {
        GlobalLog.Configure(
            new LogManageOptions(Path.Combine(root, "Log"), 7),
            new LogContext("UNITTEST", "TOOLS-COMMON-TEST"));
    }
}

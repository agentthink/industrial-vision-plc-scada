using ToolsCommon.Core.LogManage;

namespace ToolsCommon.Core.FaultSim;

public enum FaultScenarioKind
{
    PlcDisconnected,
    CameraOffline,
    DiskFull,
    OnnxModelCorrupted,
    EmergencyStop
}

public enum FaultLevel
{
    Warning = 1,
    DeviceFault = 2,
    EmergencyStop = 3
}

public sealed record FaultScenario(FaultScenarioKind Kind, FaultLevel Level, string DisplayName, string LinkageAction);

public sealed record FaultEvent(FaultScenario Scenario, bool Active, DateTimeOffset OccurredAt);

public interface IAlarmPopup
{
    void ShowAlarm(FaultEvent faultEvent);
}

public interface IInterlockController
{
    void StopLine(FaultScenario scenario);

    void RestoreLine(FaultScenario scenario);
}

public sealed class InMemoryAlarmPopup : IAlarmPopup
{
    public List<FaultEvent> Events { get; } = [];

    public void ShowAlarm(FaultEvent faultEvent) => Events.Add(faultEvent);
}

public sealed class InMemoryInterlockController : IInterlockController
{
    public List<string> Actions { get; } = [];

    public void StopLine(FaultScenario scenario) => Actions.Add($"STOP:{scenario.Kind}");

    public void RestoreLine(FaultScenario scenario) => Actions.Add($"RESTORE:{scenario.Kind}");
}

public sealed class FaultSimulationService
{
    private readonly IAlarmPopup _alarmPopup;
    private readonly IInterlockController _interlockController;
    private readonly SharedFaultEventBus _sharedEventBus = new();
    private readonly Dictionary<FaultScenarioKind, FaultEvent> _active = [];

    public FaultSimulationService(IAlarmPopup alarmPopup, IInterlockController interlockController)
    {
        _alarmPopup = alarmPopup;
        _interlockController = interlockController;
    }

    public IReadOnlyCollection<FaultEvent> ActiveFaults => _active.Values;

    public IReadOnlyList<FaultScenario> Scenarios { get; } =
    [
        new(FaultScenarioKind.PlcDisconnected, FaultLevel.DeviceFault, "可编程控制器通信断线", "缓存业务数据并停止控制器写回。"),
        new(FaultScenarioKind.CameraOffline, FaultLevel.DeviceFault, "工业相机离线", "停止图像采集并触发设备报警。"),
        new(FaultScenarioKind.DiskFull, FaultLevel.Warning, "磁盘空间满溢", "阻止不良图片写入并提醒操作员。"),
        new(FaultScenarioKind.OnnxModelCorrupted, FaultLevel.DeviceFault, "AI模型损坏", "切换备用模型或停止推理。"),
        new(FaultScenarioKind.EmergencyStop, FaultLevel.EmergencyStop, "产线急停", "立即执行联锁停机。")
    ];

    public FaultEvent Trigger(FaultScenarioKind kind)
    {
        var scenario = Scenarios.Single(x => x.Kind == kind);
        var fault = new FaultEvent(scenario, true, DateTimeOffset.Now);
        _active[kind] = fault;
        _interlockController.StopLine(scenario);
        _alarmPopup.ShowAlarm(fault);
        _sharedEventBus.Publish(ToSharedEvent(fault));
        GlobalLog.Error($"故障已触发。类型={scenario.DisplayName}; 等级={scenario.Level}; 联动动作={scenario.LinkageAction}; Fault triggered. kind={kind}");
        return fault;
    }

    public FaultEvent Recover(FaultScenarioKind kind)
    {
        var scenario = Scenarios.Single(x => x.Kind == kind);
        var fault = new FaultEvent(scenario, false, DateTimeOffset.Now);
        _active.Remove(kind);
        _interlockController.RestoreLine(scenario);
        _sharedEventBus.Publish(ToSharedEvent(fault));
        GlobalLog.Info($"故障已恢复。类型={scenario.DisplayName}; 联动动作={scenario.LinkageAction}");
        return fault;
    }

    private static SharedFaultEvent ToSharedEvent(FaultEvent fault)
    {
        return new SharedFaultEvent(
            Guid.NewGuid().ToString("N"),
            fault.Scenario.Kind.ToString(),
            fault.Scenario.DisplayName,
            ToLevelText(fault.Scenario.Level),
            fault.Active ? "已触发" : "已恢复",
            fault.Scenario.LinkageAction,
            fault.Active,
            fault.OccurredAt);
    }

    private static string ToLevelText(FaultLevel level) => level switch
    {
        FaultLevel.Warning => "一级预警",
        FaultLevel.DeviceFault => "二级设备故障",
        FaultLevel.EmergencyStop => "三级急停",
        _ => "未知等级"
    };
}

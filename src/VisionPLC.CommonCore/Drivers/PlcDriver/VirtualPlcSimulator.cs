namespace VisionPLC.CommonCore.Drivers.PlcDriver;

/// <summary>
/// 虚拟 PLC 仿真接口，面向售前演示、单元测试和故障仿真面板。
/// </summary>
public interface IVirtualPlcSimulator
{
    /// <summary>
    /// 启动虚拟 PLC。
    /// </summary>
    Task StartAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// 模拟来料触发。
    /// </summary>
    Task SimulateIncomingAsync(string? partId = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// 模拟急停或解除急停。
    /// </summary>
    Task SimulateEmergencyStopAsync(bool enabled, CancellationToken cancellationToken = default);

    /// <summary>
    /// 模拟通信断线。
    /// </summary>
    Task SimulateCommunicationOfflineAsync(TimeSpan duration, CancellationToken cancellationToken = default);

    /// <summary>
    /// 复位全部仿真点位。
    /// </summary>
    Task ResetAsync(CancellationToken cancellationToken = default);
}

/// <summary>
/// 虚拟 PLC 仿真辅助类，支持 Modbus Slave 点位配置文件导入和来料、急停、断线模拟。
/// </summary>
public sealed class VirtualPlcSimulator : IVirtualPlcSimulator, IAsyncDisposable
{
    private readonly PlcConnectionOptions _options;

    public VirtualPlcSimulator(
        string stationName = "PLC-虚拟进料站",
        string? pointMapFile = null,
        int addressOffset = 0)
    {
        var points = !string.IsNullOrWhiteSpace(pointMapFile) && File.Exists(pointMapFile)
            ? new PlcPointMapLoader().LoadFromCsv(pointMapFile, addressOffset)
            : PlcPointMapLoader.CreateDefaultPointMap(addressOffset);
        Driver = new InMemoryPlcDriver(stationName, points);
        _options = new PlcConnectionOptions(PlcProtocol.ModbusTcp, "127.0.0.1", 502);
    }

    /// <summary>
    /// 内置虚拟 PLC 驱动，可直接交给业务调度服务使用。
    /// </summary>
    public InMemoryPlcDriver Driver { get; }

    /// <inheritdoc />
    public async Task StartAsync(CancellationToken cancellationToken = default)
    {
        await Driver.ConnectAsync(_options, cancellationToken);
        await ResetAsync(cancellationToken);
        PlcLog.Info($"虚拟 PLC 已启动：Station={Driver.StationName}");
    }

    /// <inheritdoc />
    public async Task SimulateIncomingAsync(string? partId = null, CancellationToken cancellationToken = default)
    {
        EnsureStarted();
        await Driver.WriteBoolAsync("IncomingTrigger", true, cancellationToken);
        if (ushort.TryParse(partId, out var partNumber))
        {
            await Driver.WriteUInt16Async("PartId", partNumber, cancellationToken);
        }

        PlcLog.Info($"虚拟 PLC 模拟来料：Station={Driver.StationName}, PartId={partId ?? "未指定"}");
    }

    /// <inheritdoc />
    public async Task SimulateEmergencyStopAsync(bool enabled, CancellationToken cancellationToken = default)
    {
        EnsureStarted();
        await Driver.WriteBoolAsync("EmergencyStop", enabled, cancellationToken);
        if (enabled)
        {
            await Driver.WriteUInt16Async("AlarmCode", 9001, cancellationToken);
            PlcLog.Fatal($"虚拟 PLC 模拟急停：Station={Driver.StationName}");
            return;
        }

        await Driver.WriteUInt16Async("AlarmCode", 0, cancellationToken);
        PlcLog.Info($"虚拟 PLC 解除急停：Station={Driver.StationName}");
    }

    /// <inheritdoc />
    public async Task SimulateCommunicationOfflineAsync(TimeSpan duration, CancellationToken cancellationToken = default)
    {
        EnsureStarted();
        Driver.SimulateOffline($"虚拟 PLC 模拟断线 {duration.TotalSeconds:F1}s");
        if (duration > TimeSpan.Zero)
        {
            await Task.Delay(duration, cancellationToken);
            await Driver.ConnectAsync(_options, cancellationToken);
        }
    }

    /// <inheritdoc />
    public async Task ResetAsync(CancellationToken cancellationToken = default)
    {
        EnsureStarted();
        await Driver.WriteBoolAsync("IncomingTrigger", false, cancellationToken);
        await Driver.WriteBoolAsync("VisionBusy", false, cancellationToken);
        await Driver.WriteBoolAsync("VisionDone", false, cancellationToken);
        await Driver.WriteBoolAsync("ResultOK", false, cancellationToken);
        await Driver.WriteBoolAsync("ResultNG", false, cancellationToken);
        await Driver.WriteBoolAsync("EmergencyStop", false, cancellationToken);
        await Driver.WriteBoolAsync("FaultReset", false, cancellationToken);
        await Driver.WriteUInt16Async("DefectCode", 0, cancellationToken);
        await Driver.WriteUInt16Async("AlarmCode", 0, cancellationToken);
        await Driver.WriteUInt16Async("CycleTimeMs", 0, cancellationToken);
    }

    /// <inheritdoc />
    public ValueTask DisposeAsync() => Driver.DisposeAsync();

    private void EnsureStarted()
    {
        if (!Driver.IsConnected)
        {
            throw new InvalidOperationException("虚拟 PLC 尚未启动，请先调用 StartAsync。");
        }
    }
}

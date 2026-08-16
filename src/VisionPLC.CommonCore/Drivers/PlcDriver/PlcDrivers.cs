namespace VisionPLC.CommonCore.Drivers.PlcDriver;

/// <summary>
/// 内存 PLC 驱动，用于单元测试、零硬件仿真和业务流程联调。
/// </summary>
public sealed class InMemoryPlcDriver : PlcDriverBase
{
    public InMemoryPlcDriver(
        string stationName = "PLC-虚拟站",
        IReadOnlyDictionary<string, PlcPoint>? points = null,
        PlcPendingWriteCache? pendingWriteCache = null)
        : base(stationName, points, pendingWriteCache)
    {
    }

    /// <summary>
    /// 内存驱动无需真实网络连接，连接阶段只校验协议配置并进入在线状态。
    /// </summary>
    protected override Task OpenCoreAsync(PlcConnectionOptions options, CancellationToken cancellationToken)
    {
        return Task.CompletedTask;
    }
}

/// <summary>
/// Modbus TCP 驱动，封装寄存器、线圈和输入输出读写。
/// </summary>
public class ModbusTcpDriver : PlcDriverBase
{
    public ModbusTcpDriver(
        string stationName = "PLC-Modbus站",
        IReadOnlyDictionary<string, PlcPoint>? points = null,
        PlcPendingWriteCache? pendingWriteCache = null)
        : base(stationName, points, pendingWriteCache)
    {
    }

    /// <summary>
    /// Modbus TCP 连接入口。现场接入真实 PLC 时在此绑定 HslCommunication 的 ModbusTcpNet。
    /// 当前实现保留统一接口和点位映射，便于无硬件环境编译、测试和仿真。
    /// </summary>
    protected override Task OpenCoreAsync(PlcConnectionOptions options, CancellationToken cancellationToken)
    {
        if (options.Protocol != PlcProtocol.ModbusTcp)
        {
            throw new ArgumentException("ModbusTcpDriver 仅支持 ModbusTcp 协议。", nameof(options));
        }

        PlcLog.Info($"Modbus TCP 驱动初始化：Station={StationName}, Host={options.Host}, Port={options.Port}");
        return Task.CompletedTask;
    }
}

/// <summary>
/// 兼容既有代码命名的 Modbus TCP PLC 驱动。
/// </summary>
public sealed class ModbusTcpPlcDriver : ModbusTcpDriver
{
    public ModbusTcpPlcDriver(
        string stationName = "PLC-Modbus站",
        IReadOnlyDictionary<string, PlcPoint>? points = null,
        PlcPendingWriteCache? pendingWriteCache = null)
        : base(stationName, points, pendingWriteCache)
    {
    }
}

/// <summary>
/// Siemens S7 驱动，面向 S7-1200/1500 统一封装 DB、M、I、Q 地址读写。
/// </summary>
public class S7Driver : PlcDriverBase
{
    public S7Driver(
        string stationName = "PLC-S7站",
        IReadOnlyDictionary<string, PlcPoint>? points = null,
        PlcPendingWriteCache? pendingWriteCache = null)
        : base(stationName, points, pendingWriteCache)
    {
    }

    /// <summary>
    /// Siemens S7 连接入口。现场接入真实 PLC 时在此绑定 HslCommunication 的 SiemensS7Net。
    /// 当前实现保留统一接口和点位映射，便于标准版和高端版先完成业务闭环。
    /// </summary>
    protected override Task OpenCoreAsync(PlcConnectionOptions options, CancellationToken cancellationToken)
    {
        if (options.Protocol != PlcProtocol.SiemensS7)
        {
            throw new ArgumentException("S7Driver 仅支持 SiemensS7 协议。", nameof(options));
        }

        PlcLog.Info($"Siemens S7 驱动初始化：Station={StationName}, Host={options.Host}, Port={options.Port}");
        return Task.CompletedTask;
    }
}

/// <summary>
/// 兼容既有代码命名的 Siemens S7 PLC 驱动。
/// </summary>
public sealed class S7PlcDriver : S7Driver
{
    public S7PlcDriver(
        string stationName = "PLC-S7站",
        IReadOnlyDictionary<string, PlcPoint>? points = null,
        PlcPendingWriteCache? pendingWriteCache = null)
        : base(stationName, points, pendingWriteCache)
    {
    }
}

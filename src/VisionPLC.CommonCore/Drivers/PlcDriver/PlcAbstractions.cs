namespace VisionPLC.CommonCore.Drivers.PlcDriver;

/// <summary>
/// PLC 通信协议类型，业务层只依赖枚举和统一接口，不依赖具体品牌实现。
/// </summary>
public enum PlcProtocol
{
    /// <summary>
    /// Modbus TCP 协议，常用于虚拟 PLC、Modbus Slave 和通用网关。
    /// </summary>
    ModbusTcp,

    /// <summary>
    /// Siemens S7 协议，适配 S7-1200/1500 系列 PLC。
    /// </summary>
    SiemensS7
}

/// <summary>
/// PLC 地址类型，统一屏蔽 Modbus 与 S7 的底层地址差异。
/// </summary>
public enum PlcAddressType
{
    Coil,
    DiscreteInput,
    HoldingRegister,
    InputRegister
}

/// <summary>
/// PLC 通信状态。
/// </summary>
public enum PlcCommunicationState
{
    /// <summary>
    /// 空闲，尚未连接或已释放。
    /// </summary>
    Idle,

    /// <summary>
    /// 正在连接。
    /// </summary>
    Connecting,

    /// <summary>
    /// 在线，读写和心跳正常。
    /// </summary>
    Online,

    /// <summary>
    /// 离线，等待 3 秒自动重连。
    /// </summary>
    Offline
}

/// <summary>
/// PLC 连接参数。
/// </summary>
public sealed record PlcConnectionOptions(
    PlcProtocol Protocol,
    string Host,
    int Port,
    int StationNumber = 1,
    int TimeoutMilliseconds = 3000,
    int ReconnectIntervalMilliseconds = 3000,
    int HeartbeatIntervalMilliseconds = 1000);

/// <summary>
/// PLC 点位定义。
/// </summary>
public sealed record PlcPoint(
    string Name,
    string Address,
    PlcAddressType AddressType,
    string Description = "",
    bool CanRead = true,
    bool CanWrite = true,
    object? DefaultValue = null,
    int AddressOffset = 0);

/// <summary>
/// PLC 信号快照，用于一次性读取来料、急停、复位、心跳等信号。
/// </summary>
public sealed record PlcSignalSnapshot(
    bool IncomingTrigger,
    bool EmergencyStop,
    bool FaultReset,
    bool Heartbeat,
    DateTimeOffset Timestamp);

/// <summary>
/// PLC 检测结果回写模型。
/// </summary>
public sealed record PlcInspectionWrite(
    bool IsOk,
    int DefectCode,
    int CycleTimeMilliseconds,
    string TraceId);

/// <summary>
/// PLC 点位统一读写接口，上层业务只能使用点位名，禁止直接操作底层寄存器地址。
/// </summary>
public interface IPlcPointAccessor
{
    /// <summary>
    /// 读取布尔点位。
    /// </summary>
    Task<bool> ReadBoolAsync(string pointName, CancellationToken cancellationToken = default);

    /// <summary>
    /// 读取 16 位无符号寄存器点位。
    /// </summary>
    Task<ushort> ReadUInt16Async(string pointName, CancellationToken cancellationToken = default);

    /// <summary>
    /// 写入布尔点位。
    /// </summary>
    Task WriteBoolAsync(string pointName, bool value, CancellationToken cancellationToken = default);

    /// <summary>
    /// 写入 16 位无符号寄存器点位。
    /// </summary>
    Task WriteUInt16Async(string pointName, ushort value, CancellationToken cancellationToken = default);

    /// <summary>
    /// 批量读取点位，减少多次网络往返。
    /// </summary>
    Task<IReadOnlyDictionary<string, object>> ReadBatchAsync(IEnumerable<string> pointNames, CancellationToken cancellationToken = default);
}

/// <summary>
/// PLC 驱动统一接口，真实 Modbus TCP、S7 和虚拟 PLC 均实现该接口。
/// </summary>
public interface IPlcDriver : IPlcPointAccessor, IAsyncDisposable
{
    /// <summary>
    /// 当前是否在线。
    /// </summary>
    bool IsConnected { get; }

    /// <summary>
    /// 当前通信状态。
    /// </summary>
    PlcCommunicationState State { get; }

    /// <summary>
    /// 最后一次成功通信时间。
    /// </summary>
    DateTimeOffset? LastSuccessfulCommunicationTime { get; }

    /// <summary>
    /// 连接 PLC。
    /// </summary>
    Task ConnectAsync(PlcConnectionOptions options, CancellationToken cancellationToken = default);

    /// <summary>
    /// 读取产线关键输入信号。
    /// </summary>
    Task<PlcSignalSnapshot> ReadSignalsAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// 写入视觉检测结果。
    /// </summary>
    Task WriteInspectionResultAsync(PlcInspectionWrite result, CancellationToken cancellationToken = default);

    /// <summary>
    /// 写入心跳位。
    /// </summary>
    Task WriteHeartbeatAsync(bool value, CancellationToken cancellationToken = default);
}

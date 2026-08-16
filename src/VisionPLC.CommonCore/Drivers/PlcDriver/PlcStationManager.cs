using System.Collections.Concurrent;

namespace VisionPLC.CommonCore.Drivers.PlcDriver;

/// <summary>
/// PLC 站点配置，支持多设备 IP、端口、站号、地址偏移和轮询周期独立配置。
/// </summary>
public sealed record PlcStationConfig(
    string StationName,
    PlcProtocol Protocol,
    string Host,
    int Port,
    int StationNumber,
    int AddressOffset = 0,
    int PollingIntervalMilliseconds = 100,
    int TimeoutMilliseconds = 3000,
    string PointMapFile = "Tools/SimResource/ModbusSlave_RegisterMap.csv",
    bool UseVirtualDriver = false,
    PlcPendingWriteCacheOptions? CacheOptions = null);

/// <summary>
/// PLC 站点运行时信息。
/// </summary>
public sealed record PlcStationRuntime(
    PlcStationConfig Config,
    IPlcDriver Driver,
    DateTimeOffset ConnectedAt);

/// <summary>
/// 多 PLC 站点管理容器，统一维护标准版和高端版多设备并行连接。
/// </summary>
public sealed class PlcStationManager : IAsyncDisposable
{
    private readonly ConcurrentDictionary<string, PlcStationRuntime> _stations = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// 当前已注册站点名称。
    /// </summary>
    public IReadOnlyCollection<string> StationNames => _stations.Keys.ToArray();

    /// <summary>
    /// 注册并连接一个 PLC 站点。
    /// </summary>
    public async Task<IPlcDriver> RegisterAsync(PlcStationConfig config, CancellationToken cancellationToken = default)
    {
        var pointMap = LoadPointMap(config);
        var cache = CreateCache(config);
        var driver = CreateDriver(config, pointMap, cache);
        var options = new PlcConnectionOptions(
            config.Protocol,
            config.Host,
            config.Port,
            config.StationNumber,
            config.TimeoutMilliseconds);

        if (cache is not null)
        {
            await cache.LoadPersistedAsync(cancellationToken);
        }

        await driver.ConnectAsync(options, cancellationToken);
        _stations[config.StationName] = new PlcStationRuntime(config, driver, DateTimeOffset.Now);
        PlcLog.Info($"PLC 站点注册成功：Station={config.StationName}, Protocol={config.Protocol}, Host={config.Host}, Port={config.Port}");
        return driver;
    }

    /// <summary>
    /// 注册一个内存虚拟站点，便于 Demo_Light 和售前无硬件演示。
    /// </summary>
    public Task<IPlcDriver> RegisterInMemoryStationAsync(PlcStationConfig config, CancellationToken cancellationToken = default)
        => RegisterAsync(config with { UseVirtualDriver = true }, cancellationToken);

    /// <summary>
    /// 获取必需站点，不存在时抛出明确异常。
    /// </summary>
    public IPlcDriver GetRequired(string stationName)
    {
        return _stations.TryGetValue(stationName, out var runtime)
            ? runtime.Driver
            : throw new KeyNotFoundException($"PLC 站点不存在：{stationName}");
    }

    /// <summary>
    /// 尝试获取站点。
    /// </summary>
    public bool TryGet(string stationName, out IPlcDriver? driver)
    {
        if (_stations.TryGetValue(stationName, out var runtime))
        {
            driver = runtime.Driver;
            return true;
        }

        driver = null;
        return false;
    }

    /// <summary>
    /// 获取全部站点运行时信息。
    /// </summary>
    public IReadOnlyCollection<PlcStationRuntime> GetRuntimes() => _stations.Values.ToArray();

    /// <inheritdoc />
    public async ValueTask DisposeAsync()
    {
        foreach (var runtime in _stations.Values)
        {
            await runtime.Driver.DisposeAsync();
        }

        _stations.Clear();
    }

    private static IReadOnlyDictionary<string, PlcPoint> LoadPointMap(PlcStationConfig config)
    {
        return File.Exists(config.PointMapFile)
            ? new PlcPointMapLoader().LoadFromCsv(config.PointMapFile, config.AddressOffset)
            : PlcPointMapLoader.CreateDefaultPointMap(config.AddressOffset);
    }

    private static PlcPendingWriteCache? CreateCache(PlcStationConfig config)
    {
        if (config.CacheOptions is null)
        {
            return null;
        }

        return new PlcPendingWriteCache(config.CacheOptions);
    }

    private static IPlcDriver CreateDriver(
        PlcStationConfig config,
        IReadOnlyDictionary<string, PlcPoint> pointMap,
        PlcPendingWriteCache? cache)
    {
        if (config.UseVirtualDriver)
        {
            return new InMemoryPlcDriver(config.StationName, pointMap, cache);
        }

        return config.Protocol switch
        {
            PlcProtocol.ModbusTcp => new ModbusTcpDriver(config.StationName, pointMap, cache),
            PlcProtocol.SiemensS7 => new S7Driver(config.StationName, pointMap, cache),
            _ => throw new NotSupportedException($"不支持的 PLC 协议：{config.Protocol}")
        };
    }
}

/// <summary>
/// 高端版 OPC UA / MQTT 转发扩展接口预留。
/// </summary>
public interface IPlcTelemetryPublisher
{
    /// <summary>
    /// 发布 PLC 状态到外部系统，例如 OPC UA、MQTT 或 Web 看板。
    /// </summary>
    Task PublishStateAsync(string stationName, PlcCommunicationState state, CancellationToken cancellationToken = default);

    /// <summary>
    /// 发布 PLC 点位快照到外部系统。
    /// </summary>
    Task PublishSnapshotAsync(string stationName, PlcSignalSnapshot snapshot, CancellationToken cancellationToken = default);

    /// <summary>
    /// 发布检测结果写回事件到外部系统。
    /// </summary>
    Task PublishInspectionWriteAsync(string stationName, PlcInspectionWrite result, CancellationToken cancellationToken = default);
}

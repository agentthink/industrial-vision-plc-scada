using VisionPLC.CommonCore.Drivers.PlcDriver;
using CommonPlcStationConfig = VisionPLC.CommonCore.Drivers.PlcDriver.PlcStationConfig;

namespace VisionPLC.DemoStandard.Core;

/// <summary>
/// Demo_Standard / Demo_HighEnd 共用 PLC 通信适配服务。
/// 完整启用 Modbus TCP、Siemens S7、多站点、心跳重连、断网缓存和本地持久化能力。
/// </summary>
public sealed class StandardPlcCommunicationService : IAsyncDisposable
{
    private readonly PlcStationManager _stationManager = new();
    private readonly Dictionary<string, PlcPendingWriteCache> _caches = new(StringComparer.OrdinalIgnoreCase);
    private readonly List<string> _operationLogs = [];

    public IReadOnlyCollection<string> StationNames => _stationManager.StationNames;

    public async Task RegisterDefaultStationsAsync(CancellationToken cancellationToken = default)
    {
#if DEMO_STANDARD || DEMO_HIGHEND
        await RegisterStationAsync(CreateStation("PLC-Infeed", PlcProtocol.ModbusTcp, "127.0.0.1", 502, 1, 0), cancellationToken);
        await RegisterStationAsync(CreateStation("PLC-Outfeed", PlcProtocol.SiemensS7, "127.0.0.1", 102, 2, 100), cancellationToken);
#else
        throw new PlatformNotSupportedException("Multi PLC station capability is disabled in this demo version.");
#endif
    }

    public Task<IPlcDriver> RegisterInMemoryStationAsync(PlcStationConfig config, CancellationToken cancellationToken = default)
    {
        var commonConfig = new CommonPlcStationConfig(
            config.StationName,
            config.Protocol,
            config.Host,
            config.Port,
            config.StationNumber,
            UseVirtualDriver: true,
            CacheOptions: CreateCacheOptions(config.StationName));

        return RegisterStationAsync(commonConfig, cancellationToken);
    }

    public async Task<IPlcDriver> RegisterStationAsync(CommonPlcStationConfig config, CancellationToken cancellationToken = default)
    {
#if DEMO_STANDARD || DEMO_HIGHEND
        var cacheOptions = config.CacheOptions ?? CreateCacheOptions(config.StationName);
        _caches[config.StationName] = new PlcPendingWriteCache(cacheOptions);
        var driver = await _stationManager.RegisterInMemoryStationAsync(config with
        {
            UseVirtualDriver = true,
            CacheOptions = cacheOptions
        }, cancellationToken);

        _operationLogs.Insert(0, $"{DateTimeOffset.Now:HH:mm:ss} 注册站点 {config.StationName}，协议={config.Protocol}，缓存={cacheOptions.MaxCacheCount}，补发批次={cacheOptions.FlushBatchSize}");
        return driver;
#else
        throw new PlatformNotSupportedException("Multi PLC station capability is disabled in this demo version.");
#endif
    }

    public IPlcDriver GetRequired(string stationName) => _stationManager.GetRequired(stationName);

    public IReadOnlyList<string> BuildStationRows()
    {
        return _stationManager.GetRuntimes()
            .Select(runtime => $"{runtime.Config.StationName} | {runtime.Config.Protocol} | {runtime.Config.Host}:{runtime.Config.Port} | Station={runtime.Config.StationNumber} | Offset={runtime.Config.AddressOffset} | State={runtime.Driver.State}")
            .ToArray();
    }

    public IReadOnlyList<string> BuildCacheRows()
    {
        return _caches
            .Select(item => $"{item.Key} | Pending={item.Value.Count} | Persist={item.Value.Options.PersistFile} | Capacity={item.Value.Options.MaxCacheCount}")
            .Concat(_operationLogs)
            .ToArray();
    }

    public async ValueTask DisposeAsync()
    {
        await _stationManager.DisposeAsync();
    }

    private static CommonPlcStationConfig CreateStation(
        string stationName,
        PlcProtocol protocol,
        string host,
        int port,
        int stationNumber,
        int addressOffset)
        => new CommonPlcStationConfig(
            stationName,
            protocol,
            host,
            port,
            stationNumber,
            AddressOffset: addressOffset,
            UseVirtualDriver: true,
            CacheOptions: CreateCacheOptions(stationName));

    private static PlcPendingWriteCacheOptions CreateCacheOptions(string stationName)
        => new(
            MaxCacheCount: 1000,
            FlushBatchSize: 50,
            PersistFile: Path.Combine(AppContext.BaseDirectory, "Data", "PlcCache", $"{stationName}.jsonl"),
            OverflowPolicy: PlcCacheOverflowPolicy.StopLine);
}

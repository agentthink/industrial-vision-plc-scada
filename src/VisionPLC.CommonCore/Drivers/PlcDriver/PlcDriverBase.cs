using System.Collections.Concurrent;

namespace VisionPLC.CommonCore.Drivers.PlcDriver;

/// <summary>
/// PLC 驱动抽象基类，承载状态机、点位读写、心跳检测、3 秒重连和缓存补发触发。
/// </summary>
public abstract class PlcDriverBase : IPlcDriver
{
    private readonly SemaphoreSlim _connectionLock = new(1, 1);
    private readonly ConcurrentDictionary<string, object> _runtimePoints = new(StringComparer.OrdinalIgnoreCase);
    private CancellationTokenSource? _monitorCancellation;
    private Task? _monitorTask;
    private bool _heartbeatValue;
    private bool _disposed;

    protected PlcDriverBase(
        string stationName = "PLC-默认站",
        IReadOnlyDictionary<string, PlcPoint>? points = null,
        PlcPendingWriteCache? pendingWriteCache = null)
    {
        StationName = stationName;
        Points = points ?? PlcPointMapLoader.CreateDefaultPointMap();
        PendingWriteCache = pendingWriteCache;
        InitializeDefaultPoints();
    }

    /// <summary>
    /// PLC 站点名称，用于日志、缓存和多站点管理。
    /// </summary>
    public string StationName { get; }

    /// <summary>
    /// PLC 点位表。
    /// </summary>
    public IReadOnlyDictionary<string, PlcPoint> Points { get; }

    /// <summary>
    /// 当前连接参数。
    /// </summary>
    protected PlcConnectionOptions? Options { get; private set; }

    /// <summary>
    /// 断网缓存管理器，连接恢复后自动触发补发。
    /// </summary>
    protected PlcPendingWriteCache? PendingWriteCache { get; }

    /// <inheritdoc />
    public bool IsConnected => State == PlcCommunicationState.Online;

    /// <inheritdoc />
    public PlcCommunicationState State { get; protected set; } = PlcCommunicationState.Idle;

    /// <inheritdoc />
    public DateTimeOffset? LastSuccessfulCommunicationTime { get; protected set; }

    /// <inheritdoc />
    public PlcInspectionWrite? LastInspectionWrite { get; protected set; }

    /// <inheritdoc />
    public async Task ConnectAsync(PlcConnectionOptions options, CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        await _connectionLock.WaitAsync(cancellationToken);
        try
        {
            Options = options;
            State = PlcCommunicationState.Connecting;
            await OpenCoreAsync(options, cancellationToken);
            MarkOnline();
            StartMonitorLoop();
            PlcLog.Info($"PLC 连接成功：Station={StationName}, Protocol={options.Protocol}, Host={options.Host}, Port={options.Port}");
        }
        catch (Exception ex)
        {
            State = PlcCommunicationState.Offline;
            PlcLog.Error($"PLC 连接失败：Station={StationName}, Protocol={options.Protocol}, Host={options.Host}, Port={options.Port}", ex);
            throw;
        }
        finally
        {
            _connectionLock.Release();
        }
    }

    /// <inheritdoc />
    public virtual async Task<PlcSignalSnapshot> ReadSignalsAsync(CancellationToken cancellationToken = default)
    {
        EnsureConnected();
        var snapshot = new PlcSignalSnapshot(
            await ReadBoolAsync("IncomingTrigger", cancellationToken),
            await ReadBoolAsync("EmergencyStop", cancellationToken),
            await ReadBoolAsync("FaultReset", cancellationToken),
            await ReadBoolAsync("Heartbeat", cancellationToken),
            DateTimeOffset.Now);
        MarkCommunicationSuccess();
        return snapshot;
    }

    /// <inheritdoc />
    public virtual async Task WriteInspectionResultAsync(PlcInspectionWrite result, CancellationToken cancellationToken = default)
    {
        if (!IsConnected)
        {
            await CachePendingWriteAsync(result, cancellationToken);
            return;
        }

        try
        {
            LastInspectionWrite = result;
            await WriteBoolAsync("VisionBusy", true, cancellationToken);
            await WriteUInt16Async("DefectCode", ToUInt16(result.DefectCode), cancellationToken);
            await WriteUInt16Async("CycleTimeMs", ToUInt16(result.CycleTimeMilliseconds), cancellationToken);
            await WriteBoolAsync("ResultOK", result.IsOk, cancellationToken);
            await WriteBoolAsync("ResultNG", !result.IsOk, cancellationToken);
            await WriteBoolAsync("VisionDone", true, cancellationToken);
            await IncreaseCounterAsync(result.IsOk ? "OkCount" : "NgCount", cancellationToken);
            MarkCommunicationSuccess();
        }
        catch (Exception ex)
        {
            MarkOffline(ex, "PLC 检测结果写回失败，已进入断网缓存。");
            await CachePendingWriteAsync(result, cancellationToken);
        }
    }

    /// <inheritdoc />
    public virtual Task WriteHeartbeatAsync(bool value, CancellationToken cancellationToken = default)
        => WriteBoolAsync("Heartbeat", value, cancellationToken);

    /// <inheritdoc />
    public virtual Task<bool> ReadBoolAsync(string pointName, CancellationToken cancellationToken = default)
    {
        EnsureConnected();
        var value = ReadRuntimePoint(pointName);
        MarkCommunicationSuccess();
        return Task.FromResult(value is bool boolValue && boolValue);
    }

    /// <inheritdoc />
    public virtual Task<ushort> ReadUInt16Async(string pointName, CancellationToken cancellationToken = default)
    {
        EnsureConnected();
        var value = ReadRuntimePoint(pointName);
        MarkCommunicationSuccess();
        return Task.FromResult(value switch
        {
            ushort typed => typed,
            int intValue => ToUInt16(intValue),
            bool boolValue => boolValue ? (ushort)1 : (ushort)0,
            _ => (ushort)0
        });
    }

    /// <inheritdoc />
    public virtual Task WriteBoolAsync(string pointName, bool value, CancellationToken cancellationToken = default)
    {
        EnsureConnected();
        EnsurePointWritable(pointName);
        _runtimePoints[pointName] = value;
        MarkCommunicationSuccess();
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public virtual Task WriteUInt16Async(string pointName, ushort value, CancellationToken cancellationToken = default)
    {
        EnsureConnected();
        EnsurePointWritable(pointName);
        _runtimePoints[pointName] = value;
        MarkCommunicationSuccess();
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public virtual Task<IReadOnlyDictionary<string, object>> ReadBatchAsync(IEnumerable<string> pointNames, CancellationToken cancellationToken = default)
    {
        EnsureConnected();
        var values = pointNames.ToDictionary(pointName => pointName, ReadRuntimePoint, StringComparer.OrdinalIgnoreCase);
        MarkCommunicationSuccess();
        return Task.FromResult<IReadOnlyDictionary<string, object>>(values);
    }

    /// <summary>
    /// 兼容旧 Demo 的直接设置布尔点位方法。
    /// </summary>
    public void SetBool(string pointName, bool value) => _runtimePoints[pointName] = value;

    /// <summary>
    /// 兼容旧 Demo 和单元测试的直接读取点位方法。
    /// </summary>
    public T? ReadPoint<T>(string pointName)
    {
        if (!_runtimePoints.TryGetValue(pointName, out var value))
        {
            return default;
        }

        if (value is T typedValue)
        {
            return typedValue;
        }

        if (typeof(T) == typeof(int) && value is ushort ushortValue)
        {
            return (T)(object)(int)ushortValue;
        }

        if (typeof(T) == typeof(ushort) && value is int intValue)
        {
            return (T)(object)ToUInt16(intValue);
        }

        return default;
    }

    /// <summary>
    /// 模拟通信断线，供虚拟 PLC 和故障仿真面板调用。
    /// </summary>
    public void SimulateOffline(string reason = "人工模拟通信断线")
    {
        State = PlcCommunicationState.Offline;
        PlcLog.Warn($"PLC 离线：Station={StationName}, Reason={reason}");
    }

    /// <inheritdoc />
    public async ValueTask DisposeAsync()
    {
        _disposed = true;
        _monitorCancellation?.Cancel();
        if (_monitorTask is not null)
        {
            try
            {
                await _monitorTask;
            }
            catch (OperationCanceledException)
            {
            }
        }

        await CloseCoreAsync();
        _monitorCancellation?.Dispose();
        _connectionLock.Dispose();
        State = PlcCommunicationState.Idle;
        _runtimePoints.Clear();
    }

    /// <summary>
    /// 协议子类打开底层连接。真实项目中由 HslCommunication 完成具体连接。
    /// </summary>
    protected abstract Task OpenCoreAsync(PlcConnectionOptions options, CancellationToken cancellationToken);

    /// <summary>
    /// 协议子类关闭底层连接。
    /// </summary>
    protected virtual Task CloseCoreAsync() => Task.CompletedTask;

    /// <summary>
    /// 标记通信成功。
    /// </summary>
    protected void MarkCommunicationSuccess()
    {
        LastSuccessfulCommunicationTime = DateTimeOffset.Now;
        if (State != PlcCommunicationState.Online)
        {
            State = PlcCommunicationState.Online;
        }
    }

    /// <summary>
    /// 标记连接在线。
    /// </summary>
    protected void MarkOnline()
    {
        State = PlcCommunicationState.Online;
        LastSuccessfulCommunicationTime = DateTimeOffset.Now;
    }

    /// <summary>
    /// 标记离线并记录日志。
    /// </summary>
    protected void MarkOffline(Exception exception, string message)
    {
        State = PlcCommunicationState.Offline;
        PlcLog.Error($"{message} Station={StationName}", exception);
    }

    private void InitializeDefaultPoints()
    {
        foreach (var point in Points.Values)
        {
            _runtimePoints.TryAdd(point.Name, point.DefaultValue ?? GetDefaultValue(point.AddressType));
        }
    }

    private object ReadRuntimePoint(string pointName)
    {
        EnsurePointReadable(pointName);
        return _runtimePoints.TryGetValue(pointName, out var value)
            ? value
            : Points.TryGetValue(pointName, out var point)
                ? point.DefaultValue ?? GetDefaultValue(point.AddressType)
                : throw new KeyNotFoundException($"PLC 点位不存在：{pointName}");
    }

    private async Task IncreaseCounterAsync(string pointName, CancellationToken cancellationToken)
    {
        var current = await ReadUInt16Async(pointName, cancellationToken);
        await WriteUInt16Async(pointName, ToUInt16(current + 1), cancellationToken);
    }

    private async Task CachePendingWriteAsync(PlcInspectionWrite result, CancellationToken cancellationToken)
    {
        if (PendingWriteCache is null)
        {
            PlcLog.Warn($"PLC 未配置断网缓存，结果未写回：Station={StationName}, TraceId={result.TraceId}");
            return;
        }

        await PendingWriteCache.EnqueueAsync(PlcPendingWrite.FromInspectionWrite(StationName, result), cancellationToken);
    }

    private void StartMonitorLoop()
    {
        if (_monitorTask is { IsCompleted: false })
        {
            return;
        }

        _monitorCancellation = new CancellationTokenSource();
        _monitorTask = Task.Run(() => MonitorLoopAsync(_monitorCancellation.Token));
    }

    private async Task MonitorLoopAsync(CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            var options = Options;
            if (options is null)
            {
                await Task.Delay(1000, cancellationToken);
                continue;
            }

            if (State == PlcCommunicationState.Online)
            {
                await ExecuteHeartbeatAsync(options, cancellationToken);
                await Task.Delay(options.HeartbeatIntervalMilliseconds, cancellationToken);
                continue;
            }

            await Task.Delay(options.ReconnectIntervalMilliseconds, cancellationToken);
            await TryReconnectAsync(options, cancellationToken);
        }
    }

    private async Task ExecuteHeartbeatAsync(PlcConnectionOptions options, CancellationToken cancellationToken)
    {
        try
        {
            _heartbeatValue = !_heartbeatValue;
            await WriteHeartbeatAsync(_heartbeatValue, cancellationToken);

            if (LastSuccessfulCommunicationTime is not null &&
                DateTimeOffset.Now - LastSuccessfulCommunicationTime.Value > TimeSpan.FromMilliseconds(options.TimeoutMilliseconds))
            {
                State = PlcCommunicationState.Offline;
                PlcLog.Warn($"PLC 心跳超时：Station={StationName}, TimeoutMs={options.TimeoutMilliseconds}");
            }
        }
        catch (Exception ex)
        {
            MarkOffline(ex, "PLC 心跳写入失败。");
        }
    }

    private async Task TryReconnectAsync(PlcConnectionOptions options, CancellationToken cancellationToken)
    {
        await _connectionLock.WaitAsync(cancellationToken);
        try
        {
            State = PlcCommunicationState.Connecting;
            await OpenCoreAsync(options, cancellationToken);
            MarkOnline();
            PlcLog.Info($"PLC 自动重连成功：Station={StationName}, Host={options.Host}, Port={options.Port}");

            if (PendingWriteCache is not null)
            {
                await PendingWriteCache.FlushAsync(this, cancellationToken);
            }
        }
        catch (Exception ex)
        {
            State = PlcCommunicationState.Offline;
            PlcLog.Warn($"PLC 自动重连失败：Station={StationName}, 3 秒后重试。", ex);
        }
        finally
        {
            _connectionLock.Release();
        }
    }

    private void EnsureConnected()
    {
        if (!IsConnected)
        {
            throw new InvalidOperationException($"PLC 驱动尚未在线：Station={StationName}, State={State}");
        }
    }

    private void EnsurePointReadable(string pointName)
    {
        if (!Points.TryGetValue(pointName, out var point))
        {
            throw new KeyNotFoundException($"PLC 点位不存在：{pointName}");
        }

        if (!point.CanRead)
        {
            throw new InvalidOperationException($"PLC 点位不可读：{pointName}");
        }
    }

    private void EnsurePointWritable(string pointName)
    {
        if (!Points.TryGetValue(pointName, out var point))
        {
            throw new KeyNotFoundException($"PLC 点位不存在：{pointName}");
        }

        if (!point.CanWrite)
        {
            throw new InvalidOperationException($"PLC 点位不可写：{pointName}");
        }
    }

    private static object GetDefaultValue(PlcAddressType addressType)
    {
        return addressType is PlcAddressType.Coil or PlcAddressType.DiscreteInput ? false : (ushort)0;
    }

    private static ushort ToUInt16(int value)
    {
        return (ushort)Math.Clamp(value, ushort.MinValue, ushort.MaxValue);
    }
}

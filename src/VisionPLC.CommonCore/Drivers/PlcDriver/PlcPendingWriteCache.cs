using System.Collections.Concurrent;
using System.Text.Json;

namespace VisionPLC.CommonCore.Drivers.PlcDriver;

/// <summary>
/// PLC 待补发写回实体，用于断网期间缓存检测结果。
/// </summary>
public sealed record PlcPendingWrite(
    string StationName,
    string TraceId,
    bool IsOk,
    int DefectCode,
    int CycleTimeMilliseconds,
    int AlarmCode,
    DateTimeOffset CreatedAt,
    int RetryCount,
    string DeduplicationKey)
{
    /// <summary>
    /// 从检测结果创建缓存实体。
    /// </summary>
    public static PlcPendingWrite FromInspectionWrite(string stationName, PlcInspectionWrite result, int alarmCode = 0)
    {
        var key = $"{stationName}|{result.TraceId}|{result.DefectCode}";
        return new PlcPendingWrite(
            stationName,
            result.TraceId,
            result.IsOk,
            result.DefectCode,
            result.CycleTimeMilliseconds,
            alarmCode,
            DateTimeOffset.Now,
            0,
            key);
    }

    /// <summary>
    /// 转换为 PLC 结果写回模型。
    /// </summary>
    public PlcInspectionWrite ToInspectionWrite()
        => new(IsOk, DefectCode, CycleTimeMilliseconds, TraceId);
}

/// <summary>
/// PLC 缓存溢出处理策略。
/// </summary>
public enum PlcCacheOverflowPolicy
{
    /// <summary>
    /// 缓存溢出时抛出异常并触发停线。
    /// </summary>
    StopLine,

    /// <summary>
    /// 缓存溢出时丢弃最旧数据，通常只允许演示场景使用。
    /// </summary>
    DropOldest
}

/// <summary>
/// PLC 断网缓存配置。
/// </summary>
public sealed record PlcPendingWriteCacheOptions(
    int MaxCacheCount = 1000,
    int FlushBatchSize = 50,
    string PersistFile = "Data/PlcCache/PLC-默认站.jsonl",
    PlcCacheOverflowPolicy OverflowPolicy = PlcCacheOverflowPolicy.StopLine);

/// <summary>
/// PLC 断网缓存管理器，支持容量限制、去重、本地持久化和恢复后时序补发。
/// </summary>
public sealed class PlcPendingWriteCache
{
    private readonly ConcurrentQueue<PlcPendingWrite> _queue = new();
    private readonly ConcurrentDictionary<string, byte> _deduplicationKeys = new(StringComparer.OrdinalIgnoreCase);
    private readonly SemaphoreSlim _fileLock = new(1, 1);
    private readonly JsonSerializerOptions _jsonOptions = new(JsonSerializerDefaults.Web);

    public PlcPendingWriteCache(PlcPendingWriteCacheOptions options)
    {
        Options = options;
    }

    /// <summary>
    /// 缓存配置。
    /// </summary>
    public PlcPendingWriteCacheOptions Options { get; }

    /// <summary>
    /// 当前缓存数量。
    /// </summary>
    public int Count => _queue.Count;

    /// <summary>
    /// 加载本地未补发缓存。
    /// </summary>
    public async Task LoadPersistedAsync(CancellationToken cancellationToken = default)
    {
        if (!File.Exists(Options.PersistFile))
        {
            return;
        }

        var lines = await File.ReadAllLinesAsync(Options.PersistFile, cancellationToken);
        foreach (var line in lines.Where(static line => !string.IsNullOrWhiteSpace(line)))
        {
            try
            {
                var item = JsonSerializer.Deserialize<PlcPendingWrite>(line, _jsonOptions);
                if (item is not null)
                {
                    EnqueueInMemory(item);
                }
            }
            catch (JsonException ex)
            {
                PlcLog.Warn($"PLC 缓存文件存在无效记录：File={Options.PersistFile}", ex);
            }
        }
    }

    /// <summary>
    /// 写入待补发记录，重复追溯号会自动忽略。
    /// </summary>
    public async Task EnqueueAsync(PlcPendingWrite item, CancellationToken cancellationToken = default)
    {
        if (!EnqueueInMemory(item))
        {
            return;
        }

        await PersistAsync(cancellationToken);
        PlcLog.Warn($"PLC 写回进入断网缓存：Station={item.StationName}, TraceId={item.TraceId}, Count={Count}");
    }

    /// <summary>
    /// 网络恢复后按时间顺序批量补发。
    /// </summary>
    public async Task<int> FlushAsync(IPlcDriver driver, CancellationToken cancellationToken = default)
    {
        var flushed = 0;
        var retained = new List<PlcPendingWrite>();
        var batch = new List<PlcPendingWrite>();

        while (_queue.TryDequeue(out var item))
        {
            _deduplicationKeys.TryRemove(item.DeduplicationKey, out _);
            batch.Add(item);

            if (batch.Count >= Options.FlushBatchSize)
            {
                flushed += await FlushBatchAsync(driver, batch, retained, cancellationToken);
                batch.Clear();
            }
        }

        if (batch.Count > 0)
        {
            flushed += await FlushBatchAsync(driver, batch, retained, cancellationToken);
        }

        foreach (var item in retained.OrderBy(static item => item.CreatedAt))
        {
            EnqueueInMemory(item);
        }

        await PersistAsync(cancellationToken);
        if (flushed > 0)
        {
            PlcLog.Info($"PLC 缓存补发完成：Flushed={flushed}, Retained={retained.Count}");
        }

        return flushed;
    }

    /// <summary>
    /// 清空缓存和本地持久化文件。
    /// </summary>
    public async Task ClearAsync(CancellationToken cancellationToken = default)
    {
        while (_queue.TryDequeue(out _))
        {
        }

        _deduplicationKeys.Clear();
        await PersistAsync(cancellationToken);
    }

    private bool EnqueueInMemory(PlcPendingWrite item)
    {
        if (!_deduplicationKeys.TryAdd(item.DeduplicationKey, 0))
        {
            PlcLog.Warn($"PLC 缓存去重忽略：Station={item.StationName}, TraceId={item.TraceId}");
            return false;
        }

        if (_queue.Count >= Options.MaxCacheCount)
        {
            if (Options.OverflowPolicy == PlcCacheOverflowPolicy.DropOldest && _queue.TryDequeue(out var removed))
            {
                _deduplicationKeys.TryRemove(removed.DeduplicationKey, out _);
                PlcLog.Warn($"PLC 缓存溢出，已丢弃最旧记录：TraceId={removed.TraceId}");
            }
            else
            {
                _deduplicationKeys.TryRemove(item.DeduplicationKey, out _);
                PlcLog.Fatal($"PLC 缓存溢出，触发停线保护：MaxCacheCount={Options.MaxCacheCount}");
                throw new InvalidOperationException($"PLC 缓存溢出：MaxCacheCount={Options.MaxCacheCount}");
            }
        }

        _queue.Enqueue(item);
        return true;
    }

    private async Task<int> FlushBatchAsync(
        IPlcDriver driver,
        IEnumerable<PlcPendingWrite> batch,
        ICollection<PlcPendingWrite> retained,
        CancellationToken cancellationToken)
    {
        var flushed = 0;
        foreach (var item in batch.OrderBy(static item => item.CreatedAt))
        {
            try
            {
                await driver.WriteInspectionResultAsync(item.ToInspectionWrite(), cancellationToken);
                flushed++;
            }
            catch (Exception ex)
            {
                retained.Add(item with { RetryCount = item.RetryCount + 1 });
                PlcLog.Warn($"PLC 缓存补发失败，保留等待下次补发：TraceId={item.TraceId}", ex);
            }
        }

        return flushed;
    }

    private async Task PersistAsync(CancellationToken cancellationToken)
    {
        await _fileLock.WaitAsync(cancellationToken);
        try
        {
            var directory = Path.GetDirectoryName(Options.PersistFile);
            if (!string.IsNullOrWhiteSpace(directory))
            {
                Directory.CreateDirectory(directory);
            }

            var lines = _queue
                .OrderBy(static item => item.CreatedAt)
                .Select(item => JsonSerializer.Serialize(item, _jsonOptions))
                .ToArray();
            await File.WriteAllLinesAsync(Options.PersistFile, lines, cancellationToken);
        }
        finally
        {
            _fileLock.Release();
        }
    }
}

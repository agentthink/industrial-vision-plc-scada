using VisionPLC.CommonCore.Drivers.PlcDriver;

namespace CommonCore.UnitTest.PlcDriver;

public sealed class PlcOfflineCacheReconnectTests
{
    [Fact(DisplayName = "PLC-OFF-001 离线检测结果进入断网缓存并按TraceId去重")]
    public async Task OfflineWrite_Should_EnterCacheAndDeduplicate()
    {
        var persistFile = PlcTestWaiter.CreateTempFile("offline-cache.jsonl");
        var cache = new PlcPendingWriteCache(new PlcPendingWriteCacheOptions(
            MaxCacheCount: 10,
            FlushBatchSize: 5,
            PersistFile: persistFile));
        await using var driver = new InMemoryPlcDriver("PLC-Offline-Dedup", pendingWriteCache: cache);

        var write = new PlcInspectionWrite(false, 13, 211, "TRACE-OFF-001");
        await driver.WriteInspectionResultAsync(write);
        await driver.WriteInspectionResultAsync(write);

        Assert.Equal(1, cache.Count);
        Assert.True(File.Exists(persistFile));

        var reloadedCache = new PlcPendingWriteCache(new PlcPendingWriteCacheOptions(PersistFile: persistFile));
        await reloadedCache.LoadPersistedAsync();
        Assert.Equal(1, reloadedCache.Count);
    }

    [Fact(DisplayName = "PLC-OFF-002 缓存容量溢出按停线策略抛出异常")]
    public async Task OfflineCache_Should_ThrowWhenStopLinePolicyOverflow()
    {
        var cache = new PlcPendingWriteCache(new PlcPendingWriteCacheOptions(
            MaxCacheCount: 1,
            FlushBatchSize: 1,
            PersistFile: PlcTestWaiter.CreateTempFile("overflow-cache.jsonl"),
            OverflowPolicy: PlcCacheOverflowPolicy.StopLine));
        await using var driver = new InMemoryPlcDriver("PLC-Offline-Overflow", pendingWriteCache: cache);

        await driver.WriteInspectionResultAsync(new PlcInspectionWrite(false, 1, 100, "TRACE-OVERFLOW-001"));

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            driver.WriteInspectionResultAsync(new PlcInspectionWrite(false, 2, 101, "TRACE-OVERFLOW-002")));
    }

    [Fact(DisplayName = "PLC-OFF-003 断线后自动重连并补发缓存检测结果")]
    public async Task OfflineWrite_Should_ReconnectAndFlushCachedWrites()
    {
        var cache = new PlcPendingWriteCache(new PlcPendingWriteCacheOptions(
            MaxCacheCount: 10,
            FlushBatchSize: 5,
            PersistFile: PlcTestWaiter.CreateTempFile("reconnect-cache.jsonl")));
        await using var driver = new InMemoryPlcDriver("PLC-Offline-Reconnect", pendingWriteCache: cache);

        await driver.ConnectAsync(new PlcConnectionOptions(
            PlcProtocol.ModbusTcp,
            "127.0.0.1",
            502,
            StationNumber: 1,
            TimeoutMilliseconds: 500,
            ReconnectIntervalMilliseconds: 500,
            HeartbeatIntervalMilliseconds: 50));
        driver.SimulateOffline("单元测试模拟网络中断");

        await driver.WriteInspectionResultAsync(new PlcInspectionWrite(
            IsOk: false,
            DefectCode: 31,
            CycleTimeMilliseconds: 205,
            TraceId: "TRACE-RECONNECT-001"));

        Assert.Equal(1, cache.Count);
        Assert.Equal(PlcCommunicationState.Offline, driver.State);

        await PlcTestWaiter.WaitUntilAsync(
            () => driver.State == PlcCommunicationState.Online &&
                  cache.Count == 0 &&
                  driver.LastInspectionWrite?.TraceId == "TRACE-RECONNECT-001",
            TimeSpan.FromSeconds(3),
            "PLC 未在预期时间内完成自动重连和缓存补发。");

        Assert.True(await driver.ReadBoolAsync("ResultNG"));
        Assert.Equal((ushort)31, await driver.ReadUInt16Async("DefectCode"));
        Assert.Equal((ushort)205, await driver.ReadUInt16Async("CycleTimeMs"));
    }
}

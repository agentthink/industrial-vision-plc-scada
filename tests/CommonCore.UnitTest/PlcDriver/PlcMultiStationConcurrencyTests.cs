using VisionPLC.CommonCore.Drivers.PlcDriver;

namespace CommonCore.UnitTest.PlcDriver;

public sealed class PlcMultiStationConcurrencyTests
{
    [Fact(DisplayName = "PLC-MULTI-001 多PLC站点可并发通信且点位相互隔离")]
    public async Task MultiStationManager_Should_HandleConcurrentCommunication()
    {
        await using var manager = new PlcStationManager();
        var stationConfigs = Enumerable.Range(1, 4)
            .Select(index => new PlcStationConfig(
                StationName: $"PLC-ST-{index}",
                Protocol: PlcProtocol.ModbusTcp,
                Host: "127.0.0.1",
                Port: 502 + index,
                StationNumber: index,
                AddressOffset: index * 100,
                UseVirtualDriver: true))
            .ToArray();

        var drivers = await Task.WhenAll(stationConfigs.Select(config =>
            manager.RegisterInMemoryStationAsync(config)));

        await Task.WhenAll(drivers.Select(async (driver, index) =>
        {
            var stationIndex = index + 1;
            await driver.WriteBoolAsync("IncomingTrigger", stationIndex % 2 == 0);
            await driver.WriteUInt16Async("PartId", (ushort)(1000 + stationIndex));
            await driver.WriteInspectionResultAsync(new PlcInspectionWrite(
                IsOk: stationIndex % 2 == 1,
                DefectCode: stationIndex,
                CycleTimeMilliseconds: 100 + stationIndex,
                TraceId: $"TRACE-ST-{stationIndex}"));
        }));

        Assert.Equal(4, manager.StationNames.Count);
        Assert.All(manager.GetRuntimes(), runtime => Assert.Equal(PlcCommunicationState.Online, runtime.Driver.State));

        for (var index = 0; index < drivers.Length; index++)
        {
            var stationIndex = index + 1;
            var driver = drivers[index];

            Assert.Equal((ushort)(1000 + stationIndex), await driver.ReadUInt16Async("PartId"));
            Assert.Equal(stationIndex % 2 == 0, await driver.ReadBoolAsync("IncomingTrigger"));
            Assert.Equal((ushort)stationIndex, await driver.ReadUInt16Async("DefectCode"));
            Assert.Equal($"TRACE-ST-{stationIndex}", ((InMemoryPlcDriver)driver).LastInspectionWrite?.TraceId);
        }
    }

    [Fact(DisplayName = "PLC-MULTI-002 多站点名称索引和TryGet读取稳定")]
    public async Task MultiStationManager_Should_GetStationsByName()
    {
        await using var manager = new PlcStationManager();
        var driver = await manager.RegisterInMemoryStationAsync(new PlcStationConfig(
            StationName: "PLC-MAIN",
            Protocol: PlcProtocol.ModbusTcp,
            Host: "127.0.0.1",
            Port: 502,
            StationNumber: 1,
            UseVirtualDriver: true));

        Assert.True(manager.TryGet("PLC-MAIN", out var found));
        Assert.Same(driver, found);
        Assert.Same(driver, manager.GetRequired("PLC-MAIN"));
        Assert.False(manager.TryGet("PLC-NOT-EXISTS", out _));
        Assert.Throws<KeyNotFoundException>(() => manager.GetRequired("PLC-NOT-EXISTS"));
    }
}

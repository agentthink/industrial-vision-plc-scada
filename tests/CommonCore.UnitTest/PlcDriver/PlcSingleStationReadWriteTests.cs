using VisionPLC.CommonCore.Drivers.PlcDriver;

namespace CommonCore.UnitTest.PlcDriver;

public sealed class PlcSingleStationReadWriteTests
{
    [Fact(DisplayName = "PLC-RW-001 单PLC线圈和寄存器支持单条读写")]
    public async Task SinglePlc_Should_ReadAndWriteSingleBoolAndRegister()
    {
        await using var driver = new InMemoryPlcDriver("PLC-Unit-Single");
        await driver.ConnectAsync(PlcTestWaiter.FastReconnectOptions());

        await driver.WriteBoolAsync("IncomingTrigger", true);
        await driver.WriteUInt16Async("PartId", 1201);

        Assert.True(await driver.ReadBoolAsync("IncomingTrigger"));
        Assert.Equal((ushort)1201, await driver.ReadUInt16Async("PartId"));
        Assert.Equal(PlcCommunicationState.Online, driver.State);
        Assert.NotNull(driver.LastSuccessfulCommunicationTime);
    }

    [Fact(DisplayName = "PLC-RW-002 单PLC支持多点批量读取")]
    public async Task SinglePlc_Should_ReadBatchPoints()
    {
        await using var driver = new InMemoryPlcDriver("PLC-Unit-Batch");
        await driver.ConnectAsync(PlcTestWaiter.FastReconnectOptions());
        await driver.WriteBoolAsync("IncomingTrigger", true);
        await driver.WriteBoolAsync("EmergencyStop", false);
        await driver.WriteUInt16Async("PartId", 3301);
        await driver.WriteUInt16Async("RecipeId", 7);

        var values = await driver.ReadBatchAsync(
        [
            "IncomingTrigger",
            "EmergencyStop",
            "PartId",
            "RecipeId"
        ]);

        Assert.True((bool)values["IncomingTrigger"]);
        Assert.False((bool)values["EmergencyStop"]);
        Assert.Equal((ushort)3301, values["PartId"]);
        Assert.Equal((ushort)7, values["RecipeId"]);
    }

    [Fact(DisplayName = "PLC-RW-003 检测结果写回OK/NG、缺陷码和节拍寄存器")]
    public async Task SinglePlc_Should_WriteInspectionResultAndCounters()
    {
        await using var driver = new InMemoryPlcDriver("PLC-Unit-Result");
        await driver.ConnectAsync(PlcTestWaiter.FastReconnectOptions());

        await driver.WriteInspectionResultAsync(new PlcInspectionWrite(
            IsOk: false,
            DefectCode: 23,
            CycleTimeMilliseconds: 186,
            TraceId: "TRACE-NG-001"));

        Assert.False(await driver.ReadBoolAsync("ResultOK"));
        Assert.True(await driver.ReadBoolAsync("ResultNG"));
        Assert.True(await driver.ReadBoolAsync("VisionDone"));
        Assert.Equal((ushort)23, await driver.ReadUInt16Async("DefectCode"));
        Assert.Equal((ushort)186, await driver.ReadUInt16Async("CycleTimeMs"));
        Assert.Equal((ushort)1, await driver.ReadUInt16Async("NgCount"));
        Assert.Equal("TRACE-NG-001", driver.LastInspectionWrite?.TraceId);

        await driver.WriteInspectionResultAsync(new PlcInspectionWrite(
            IsOk: true,
            DefectCode: 0,
            CycleTimeMilliseconds: 150,
            TraceId: "TRACE-OK-001"));

        Assert.True(await driver.ReadBoolAsync("ResultOK"));
        Assert.False(await driver.ReadBoolAsync("ResultNG"));
        Assert.Equal((ushort)1, await driver.ReadUInt16Async("OkCount"));
    }
}

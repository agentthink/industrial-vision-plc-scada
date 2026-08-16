using VisionPLC.CommonCore.Drivers.PlcDriver;

namespace CommonCore.UnitTest.PlcDriver;

public sealed class PlcMachineEndToEndIntegrationTests
{
    [Fact(DisplayName = "PLC-E2E-001 Modbus来料信号触发视觉流程并完成OK结果回写")]
    public async Task IncomingSignal_Should_TriggerVisionAndWriteOkResult()
    {
        await using var driver = new ModbusTcpDriver("PLC-E2E-Modbus-Incoming");
        await driver.ConnectAsync(CreateFastModbusOptions());

        driver.SetBool("IncomingTrigger", true);
        await driver.WriteUInt16Async("PartId", 1001);

        var snapshot = await driver.ReadSignalsAsync();
        Assert.True(snapshot.IncomingTrigger);
        Assert.False(snapshot.EmergencyStop);

        await RunVisionCycleAsync(driver, snapshot, isOk: true, defectCode: 0, traceId: "TRACE-E2E-OK-001");

        Assert.True(await driver.ReadBoolAsync("VisionDone"));
        Assert.True(await driver.ReadBoolAsync("ResultOK"));
        Assert.False(await driver.ReadBoolAsync("ResultNG"));
        Assert.Equal((ushort)0, await driver.ReadUInt16Async("DefectCode"));
        Assert.Equal((ushort)128, await driver.ReadUInt16Async("CycleTimeMs"));
        Assert.Equal((ushort)1, await driver.ReadUInt16Async("OkCount"));
    }

    [Fact(DisplayName = "PLC-E2E-002 Modbus视觉NG判定结果可回写缺陷编码")]
    public async Task NgInspection_Should_WriteDefectCodeToPlc()
    {
        await using var driver = new ModbusTcpDriver("PLC-E2E-Modbus-NG");
        await driver.ConnectAsync(CreateFastModbusOptions());

        driver.SetBool("IncomingTrigger", true);
        var snapshot = await driver.ReadSignalsAsync();

        await RunVisionCycleAsync(driver, snapshot, isOk: false, defectCode: 37, traceId: "TRACE-E2E-NG-001");

        Assert.True(await driver.ReadBoolAsync("VisionDone"));
        Assert.False(await driver.ReadBoolAsync("ResultOK"));
        Assert.True(await driver.ReadBoolAsync("ResultNG"));
        Assert.Equal((ushort)37, await driver.ReadUInt16Async("DefectCode"));
        Assert.Equal((ushort)1, await driver.ReadUInt16Async("NgCount"));
    }

    [Fact(DisplayName = "PLC-E2E-003 急停置位后检测流程停机并写入报警码")]
    public async Task EmergencyStop_Should_BlockVisionCycleAndWriteAlarm()
    {
        await using var driver = new ModbusTcpDriver("PLC-E2E-Modbus-EStop");
        await driver.ConnectAsync(CreateFastModbusOptions());

        driver.SetBool("EmergencyStop", true);
        driver.SetBool("IncomingTrigger", true);

        var snapshot = await driver.ReadSignalsAsync();
        await RunVisionCycleAsync(driver, snapshot, isOk: true, defectCode: 0, traceId: "TRACE-E2E-ESTOP-001");

        Assert.True(snapshot.EmergencyStop);
        Assert.False(await driver.ReadBoolAsync("VisionBusy"));
        Assert.False(await driver.ReadBoolAsync("VisionDone"));
        Assert.False(await driver.ReadBoolAsync("ResultOK"));
        Assert.Equal((ushort)9001, await driver.ReadUInt16Async("AlarmCode"));
    }

    [Fact(DisplayName = "PLC-E2E-004 断线期间检测结果入缓存并在重连后按时序补发")]
    public async Task OfflineWrites_Should_CacheAndFlushAfterReconnect()
    {
        var persistFile = PlcTestWaiter.CreateTempFile("machine-e2e-cache.jsonl");
        var cache = new PlcPendingWriteCache(new PlcPendingWriteCacheOptions(
            MaxCacheCount: 10,
            FlushBatchSize: 2,
            PersistFile: persistFile));
        await using var driver = new ModbusTcpDriver("PLC-E2E-Modbus-Reconnect", pendingWriteCache: cache);
        await driver.ConnectAsync(CreateFastModbusOptions());

        driver.SimulateOffline("整机联调模拟Modbus Slave断线");
        await driver.WriteInspectionResultAsync(new PlcInspectionWrite(true, 0, 120, "TRACE-E2E-OFF-001"));
        await driver.WriteInspectionResultAsync(new PlcInspectionWrite(false, 21, 121, "TRACE-E2E-OFF-002"));
        await driver.WriteInspectionResultAsync(new PlcInspectionWrite(false, 22, 122, "TRACE-E2E-OFF-003"));
        await driver.WriteInspectionResultAsync(new PlcInspectionWrite(false, 22, 122, "TRACE-E2E-OFF-003"));

        Assert.Equal(PlcCommunicationState.Offline, driver.State);
        Assert.Equal(3, cache.Count);
        Assert.Equal(3, File.ReadAllLines(persistFile).Length);

        await PlcTestWaiter.WaitUntilAsync(
            () => driver.State == PlcCommunicationState.Online &&
                  cache.Count == 0 &&
                  driver.LastInspectionWrite?.TraceId == "TRACE-E2E-OFF-003",
            TimeSpan.FromSeconds(3),
            "断线恢复后未完成自动重连和缓存补发。");

        Assert.True(await driver.ReadBoolAsync("ResultNG"));
        Assert.Equal((ushort)22, await driver.ReadUInt16Async("DefectCode"));
        Assert.Empty(File.ReadAllLines(persistFile));
    }

    private static PlcConnectionOptions CreateFastModbusOptions()
        => new(
            PlcProtocol.ModbusTcp,
            "127.0.0.1",
            502,
            StationNumber: 1,
            TimeoutMilliseconds: 300,
            ReconnectIntervalMilliseconds: 100,
            HeartbeatIntervalMilliseconds: 50);

    private static async Task RunVisionCycleAsync(
        IPlcDriver driver,
        PlcSignalSnapshot snapshot,
        bool isOk,
        int defectCode,
        string traceId)
    {
        if (snapshot.EmergencyStop)
        {
            await driver.WriteBoolAsync("VisionBusy", false);
            await driver.WriteUInt16Async("AlarmCode", 9001);
            return;
        }

        if (!snapshot.IncomingTrigger)
        {
            return;
        }

        await driver.WriteBoolAsync("VisionBusy", true);
        await Task.Delay(20);
        await driver.WriteInspectionResultAsync(new PlcInspectionWrite(
            IsOk: isOk,
            DefectCode: defectCode,
            CycleTimeMilliseconds: 128,
            TraceId: traceId));
        await driver.WriteBoolAsync("VisionBusy", false);
    }
}

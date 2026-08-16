using VisionPLC.CommonCore.Drivers.PlcDriver;

namespace CommonCore.UnitTest.PlcDriver;

public sealed class PlcSignalLinkageCallbackTests
{
    [Fact(DisplayName = "PLC-LINK-001 来料信号上升沿触发拍照检测回调")]
    public async Task IncomingSignal_Should_InvokeCallback()
    {
        await using var simulator = new VirtualPlcSimulator("PLC-Signal-Incoming");
        await simulator.StartAsync();
        var callback = new TaskCompletionSource<PlcSignalSnapshot>(TaskCreationOptions.RunContinuationsAsynchronously);
        await using var probe = new TestSignalProbe(simulator.Driver, TimeSpan.FromMilliseconds(20));
        probe.IncomingTriggered += snapshot =>
        {
            callback.TrySetResult(snapshot);
            return Task.CompletedTask;
        };
        probe.Start();

        await simulator.SimulateIncomingAsync("7788");

        var snapshot = await callback.Task.WaitAsync(TimeSpan.FromSeconds(2));
        Assert.True(snapshot.IncomingTrigger);
        Assert.Equal((ushort)7788, await simulator.Driver.ReadUInt16Async("PartId"));
    }

    [Fact(DisplayName = "PLC-LINK-002 急停信号触发联锁回调并写入报警码")]
    public async Task EmergencyStopSignal_Should_InvokeInterlockCallback()
    {
        await using var simulator = new VirtualPlcSimulator("PLC-Signal-EStop");
        await simulator.StartAsync();
        var callback = new TaskCompletionSource<PlcSignalSnapshot>(TaskCreationOptions.RunContinuationsAsynchronously);
        await using var probe = new TestSignalProbe(simulator.Driver, TimeSpan.FromMilliseconds(20));
        probe.EmergencyStopChanged += snapshot =>
        {
            if (snapshot.EmergencyStop)
            {
                callback.TrySetResult(snapshot);
            }

            return Task.CompletedTask;
        };
        probe.Start();

        await simulator.SimulateEmergencyStopAsync(true);

        var snapshot = await callback.Task.WaitAsync(TimeSpan.FromSeconds(2));
        Assert.True(snapshot.EmergencyStop);
        Assert.Equal((ushort)9001, await simulator.Driver.ReadUInt16Async("AlarmCode"));

        await simulator.SimulateEmergencyStopAsync(false);
        await PlcTestWaiter.WaitUntilAsync(
            () => simulator.Driver.ReadPoint<ushort>("AlarmCode") == 0,
            TimeSpan.FromSeconds(1),
            "急停解除后报警码未复位。");
    }

    [Fact(DisplayName = "PLC-LINK-003 虚拟PLC复位后清除来料、急停和结果回写点位")]
    public async Task VirtualPlcReset_Should_ClearLinkageSignals()
    {
        await using var simulator = new VirtualPlcSimulator("PLC-Signal-Reset");
        await simulator.StartAsync();
        await simulator.SimulateIncomingAsync("9001");
        await simulator.SimulateEmergencyStopAsync(true);
        await simulator.Driver.WriteInspectionResultAsync(new PlcInspectionWrite(false, 77, 88, "TRACE-RESET-001"));

        await simulator.ResetAsync();

        Assert.False(await simulator.Driver.ReadBoolAsync("IncomingTrigger"));
        Assert.False(await simulator.Driver.ReadBoolAsync("EmergencyStop"));
        Assert.False(await simulator.Driver.ReadBoolAsync("VisionDone"));
        Assert.False(await simulator.Driver.ReadBoolAsync("ResultOK"));
        Assert.False(await simulator.Driver.ReadBoolAsync("ResultNG"));
        Assert.Equal((ushort)0, await simulator.Driver.ReadUInt16Async("AlarmCode"));
        Assert.Equal((ushort)0, await simulator.Driver.ReadUInt16Async("DefectCode"));
    }
}

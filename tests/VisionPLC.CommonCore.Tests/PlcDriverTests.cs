using VisionPLC.CommonCore.Drivers.PlcDriver;

namespace VisionPLC.CommonCore.Tests;

public sealed class PlcDriverTests
{
    [Fact]
    public async Task InMemoryPlcDriver_CanReadSignalsAndWriteResult()
    {
        await using var driver = new InMemoryPlcDriver();
        await driver.ConnectAsync(new PlcConnectionOptions(PlcProtocol.ModbusTcp, "127.0.0.1", 502));

        driver.SetBool("IncomingTrigger", true);
        driver.SetBool("EmergencyStop", false);
        driver.SetBool("FaultReset", false);
        driver.SetBool("Heartbeat", true);

        var snapshot = await driver.ReadSignalsAsync();
        Assert.True(snapshot.IncomingTrigger);
        Assert.True(snapshot.Heartbeat);

        await driver.WriteInspectionResultAsync(new PlcInspectionWrite(true, 0, 120, "T001"));

        Assert.True(driver.ReadPoint<bool>("ResultOK"));
        Assert.False(driver.ReadPoint<bool>("ResultNG"));
        Assert.Equal(120, driver.ReadPoint<int>("CycleTimeMs"));
    }
}

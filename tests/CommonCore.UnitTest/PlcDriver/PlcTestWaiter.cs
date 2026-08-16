using VisionPLC.CommonCore.Drivers.PlcDriver;

namespace CommonCore.UnitTest.PlcDriver;

internal static class PlcTestWaiter
{
    public static PlcConnectionOptions FastReconnectOptions()
        => new(
            PlcProtocol.ModbusTcp,
            "127.0.0.1",
            502,
            StationNumber: 1,
            TimeoutMilliseconds: 500,
            ReconnectIntervalMilliseconds: 100,
            HeartbeatIntervalMilliseconds: 50);

    public static string CreateTempFile(string fileName)
    {
        var directory = Path.Combine(Path.GetTempPath(), "VisionPLC_CommonCore_UnitTest", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        return Path.Combine(directory, fileName);
    }

    public static async Task WaitUntilAsync(
        Func<bool> assertion,
        TimeSpan timeout,
        string failureMessage)
    {
        var stopAt = DateTimeOffset.Now + timeout;
        while (DateTimeOffset.Now < stopAt)
        {
            if (assertion())
            {
                return;
            }

            await Task.Delay(30);
        }

        Assert.True(assertion(), failureMessage);
    }
}

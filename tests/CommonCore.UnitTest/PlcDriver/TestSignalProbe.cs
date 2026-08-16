using VisionPLC.CommonCore.Drivers.PlcDriver;

namespace CommonCore.UnitTest.PlcDriver;

internal sealed class TestSignalProbe : IAsyncDisposable
{
    private readonly IPlcDriver _driver;
    private readonly TimeSpan _pollingInterval;
    private readonly CancellationTokenSource _cancellation = new();
    private Task? _pollingTask;
    private bool _lastIncomingTrigger;
    private bool _lastEmergencyStop;

    public TestSignalProbe(IPlcDriver driver, TimeSpan pollingInterval)
    {
        _driver = driver;
        _pollingInterval = pollingInterval;
    }

    public event Func<PlcSignalSnapshot, Task>? IncomingTriggered;

    public event Func<PlcSignalSnapshot, Task>? EmergencyStopChanged;

    public void Start()
    {
        _pollingTask ??= Task.Run(PollAsync);
    }

    public async ValueTask DisposeAsync()
    {
        _cancellation.Cancel();
        if (_pollingTask is not null)
        {
            try
            {
                await _pollingTask;
            }
            catch (OperationCanceledException)
            {
            }
        }

        _cancellation.Dispose();
    }

    private async Task PollAsync()
    {
        while (!_cancellation.IsCancellationRequested)
        {
            var snapshot = await _driver.ReadSignalsAsync(_cancellation.Token);

            if (snapshot.IncomingTrigger && !_lastIncomingTrigger && IncomingTriggered is not null)
            {
                await IncomingTriggered(snapshot);
            }

            if (snapshot.EmergencyStop != _lastEmergencyStop && EmergencyStopChanged is not null)
            {
                await EmergencyStopChanged(snapshot);
            }

            _lastIncomingTrigger = snapshot.IncomingTrigger;
            _lastEmergencyStop = snapshot.EmergencyStop;

            await Task.Delay(_pollingInterval, _cancellation.Token);
        }
    }
}

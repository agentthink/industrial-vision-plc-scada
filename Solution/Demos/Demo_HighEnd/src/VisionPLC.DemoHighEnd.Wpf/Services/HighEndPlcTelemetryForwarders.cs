using VisionPLC.CommonCore.Drivers.PlcDriver;

namespace VisionPLC.DemoHighEnd.Wpf.Services;

/// <summary>
/// Demo_HighEnd PLC data forwarding extension point.
/// The current version reserves OPC UA / MQTT interfaces only and does not open a real network session.
/// </summary>
internal interface IHighEndPlcTelemetryForwarder
{
    string ChannelName { get; }

    Task<string> PublishPreviewAsync(string stationName, PlcSignalSnapshot snapshot, CancellationToken cancellationToken = default);
}

internal sealed class OpcUaPlcTelemetryForwarder : IHighEndPlcTelemetryForwarder
{
    public string ChannelName => "OPC UA";

    public Task<string> PublishPreviewAsync(string stationName, PlcSignalSnapshot snapshot, CancellationToken cancellationToken = default)
    {
        var message = $"OPC UA reserved: Station={stationName}, Trigger={snapshot.IncomingTrigger}, EStop={snapshot.EmergencyStop}, Time={snapshot.Timestamp:O}";
        return Task.FromResult(message);
    }
}

internal sealed class MqttPlcTelemetryForwarder : IHighEndPlcTelemetryForwarder
{
    public string ChannelName => "MQTT";

    public Task<string> PublishPreviewAsync(string stationName, PlcSignalSnapshot snapshot, CancellationToken cancellationToken = default)
    {
        var message = $"MQTT reserved: Station={stationName}, Trigger={snapshot.IncomingTrigger}, EStop={snapshot.EmergencyStop}, Time={snapshot.Timestamp:O}";
        return Task.FromResult(message);
    }
}

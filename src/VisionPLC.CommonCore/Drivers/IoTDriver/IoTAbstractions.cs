namespace VisionPLC.CommonCore.Drivers.IoTDriver;

/// <summary>
/// IoT 通信类型，预留 OPC UA 与 MQTT 接入。
/// </summary>
public enum IoTProtocol
{
    OpcUa,
    Mqtt
}

/// <summary>
/// IoT 连接参数。
/// </summary>
public sealed record IoTConnectionOptions(IoTProtocol Protocol, string Endpoint, string? UserName = null, string? Password = null);

/// <summary>
/// IoT 驱动接口，用于后续 MES、SCADA 或云边协同扩展。
/// </summary>
public interface IIoTDriver : IAsyncDisposable
{
    bool IsConnected { get; }

    Task ConnectAsync(IoTConnectionOptions options, CancellationToken cancellationToken = default);

    Task PublishAsync(string topic, string payload, CancellationToken cancellationToken = default);
}

/// <summary>
/// 空 IoT 驱动，Demo_Light 可使用该实现剔除外部联网依赖。
/// </summary>
public sealed class NullIoTDriver : IIoTDriver
{
    public bool IsConnected { get; private set; }

    public List<(string Topic, string Payload)> PublishedMessages { get; } = [];

    public Task ConnectAsync(IoTConnectionOptions options, CancellationToken cancellationToken = default)
    {
        IsConnected = true;
        return Task.CompletedTask;
    }

    public Task PublishAsync(string topic, string payload, CancellationToken cancellationToken = default)
    {
        if (!IsConnected)
        {
            throw new InvalidOperationException("IoT 驱动尚未连接。");
        }

        PublishedMessages.Add((topic, payload));
        return Task.CompletedTask;
    }

    public ValueTask DisposeAsync()
    {
        IsConnected = false;
        PublishedMessages.Clear();
        return ValueTask.CompletedTask;
    }
}

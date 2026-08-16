using VisionPLC.CommonCore.Drivers.PlcDriver;

namespace VisionPLC.DemoLight.WinForms.Services;

/// <summary>
/// Modbus Slave 仿真适配器，轻量版用内存 PLC 模拟来料、急停和心跳点位。
/// </summary>
internal sealed class VirtualModbusSlaveAdapter
{
    private readonly PlcDriverBase _plcDriver;

    public VirtualModbusSlaveAdapter(PlcDriverBase plcDriver)
    {
        _plcDriver = plcDriver;
    }

    public async Task StartAsync(CancellationToken cancellationToken = default)
    {
        await _plcDriver.ConnectAsync(new PlcConnectionOptions(PlcProtocol.ModbusTcp, "127.0.0.1", 502), cancellationToken);
        _plcDriver.SetBool("EmergencyStop", false);
        _plcDriver.SetBool("FaultReset", false);
        _plcDriver.SetBool("IncomingTrigger", false);
        await _plcDriver.WriteHeartbeatAsync(true, cancellationToken);
    }

    public void Stop()
    {
        _plcDriver.SetBool("IncomingTrigger", false);
        _plcDriver.SetBool("EmergencyStop", true);
    }

    public void TriggerIncoming()
    {
        _plcDriver.SetBool("IncomingTrigger", true);
    }

    public void ResetIncoming()
    {
        _plcDriver.SetBool("IncomingTrigger", false);
    }
}

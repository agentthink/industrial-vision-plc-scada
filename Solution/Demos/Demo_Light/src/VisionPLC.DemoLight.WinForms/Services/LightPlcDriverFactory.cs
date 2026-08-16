using VisionPLC.CommonCore.Drivers.PlcDriver;

namespace VisionPLC.DemoLight.WinForms.Services;

/// <summary>
/// Demo_Light PLC 裁剪策略：只允许单站 Modbus TCP 虚拟链路，不开放 S7 和多站点容器。
/// </summary>
internal static class LightPlcDriverFactory
{
    public const string StationName = "PLC-Light-Modbus-Virtual";
    public const string LockedProtocolText = "Modbus TCP";

    public static PlcDriverBase CreateSingleVirtualModbusDriver()
    {
#if DEMO_LIGHT
        return new ModbusTcpDriver(StationName);
#else
        throw new PlatformNotSupportedException("Light PLC driver factory can only be used in Demo_Light.");
#endif
    }
}

using System.Runtime.InteropServices;
using VisionPLC.CommonCore.Drivers.IoTDriver;

namespace VisionPLC.DemoHighEnd.Wpf.Services;

/// <summary>
/// 国产信创系统兼容模式。
/// </summary>
internal enum CompatibilityMode
{
    WindowsWpf,
    UosKylinCompatible,
    UnknownLinux,
    Unsupported
}

/// <summary>
/// 平台兼容适配服务，统信/麒麟分支保留为跨平台前端迁移判断入口。
/// </summary>
internal sealed class PlatformCompatibilityService
{
    public CompatibilityMode Detect()
    {
        if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
        {
            return CompatibilityMode.WindowsWpf;
        }

        if (RuntimeInformation.IsOSPlatform(OSPlatform.Linux))
        {
            var description = RuntimeInformation.OSDescription;
            return description.Contains("UOS", StringComparison.OrdinalIgnoreCase)
                || description.Contains("Kylin", StringComparison.OrdinalIgnoreCase)
                || description.Contains("麒麟", StringComparison.OrdinalIgnoreCase)
                ? CompatibilityMode.UosKylinCompatible
                : CompatibilityMode.UnknownLinux;
        }

        return CompatibilityMode.Unsupported;
    }
}

/// <summary>
/// OPC UA/MQTT 物联网网关，底层复用 CommonCore IoT 抽象。
/// </summary>
internal sealed class HighEndIotGateway
{
    private readonly IIoTDriver _driver;

    public HighEndIotGateway(IIoTDriver driver)
    {
        _driver = driver;
    }

    public async Task<string> ConnectPreviewAsync(CancellationToken cancellationToken = default)
    {
        await _driver.ConnectAsync(new IoTConnectionOptions(IoTProtocol.OpcUa, "opc.tcp://127.0.0.1:4840"), cancellationToken);
        await _driver.PublishAsync("visionplc/highend/status", "WPF 高端版 IoT 预连接成功", cancellationToken);
        return "OPC UA/MQTT 网关预留已就绪";
    }
}

/// <summary>
/// HALCON/3D 视觉预留接口。
/// </summary>
internal interface IAdvancedVisionAdapter
{
    string GetReservationStatus();
}

/// <summary>
/// HALCON 与 3D 视觉占位适配器。
/// </summary>
internal sealed class Halcon3DVisionAdapter : IAdvancedVisionAdapter
{
    public string GetReservationStatus()
    {
        return "HALCON/3D 视觉接口已预留：支持标定、点云、深度图扩展";
    }
}

/// <summary>
/// 机器人联动接口。
/// </summary>
internal interface IRobotLinkAdapter
{
    Task<string> HandshakeAsync(CancellationToken cancellationToken = default);
}

/// <summary>
/// 机器人联动占位适配器。
/// </summary>
internal sealed class RobotLinkAdapter : IRobotLinkAdapter
{
    public Task<string> HandshakeAsync(CancellationToken cancellationToken = default)
    {
        return Task.FromResult("机器人联动握手完成：预留抓取、剔除、上下料动作接口");
    }
}

/// <summary>
/// Web 报表看板服务入口。
/// </summary>
internal sealed class WebReportDashboardService
{
    public string BuildLocalEntryUrl()
    {
        return "http://127.0.0.1:5088/reports/highend";
    }
}

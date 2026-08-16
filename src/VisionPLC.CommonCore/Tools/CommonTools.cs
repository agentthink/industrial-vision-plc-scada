using log4net;
using log4net.Config;
using OfficeOpenXml;

namespace VisionPLC.CommonCore.Tools;

/// <summary>
/// 日志封装接口。
/// </summary>
public interface IAppLogger
{
    void Info(string message);

    void Warn(string message);

    void Error(string message, Exception? exception = null);
}

/// <summary>
/// log4net 日志封装。
/// </summary>
public sealed class Log4NetAppLogger : IAppLogger
{
    private readonly ILog _logger;

    public Log4NetAppLogger(string loggerName)
    {
        BasicConfigurator.Configure();
        _logger = LogManager.GetLogger(loggerName);
    }

    public void Info(string message) => _logger.Info(message);

    public void Warn(string message) => _logger.Warn(message);

    public void Error(string message, Exception? exception = null) => _logger.Error(message, exception);
}

/// <summary>
/// Excel 导出工具。
/// </summary>
public sealed class ExcelExportTool
{
    public void ExportRows(string filePath, string sheetName, IReadOnlyList<IReadOnlyDictionary<string, object?>> rows)
    {
        ExcelPackage.License.SetNonCommercialPersonal("VisionPLC Fusion Demo");
        using var package = new ExcelPackage();
        var sheet = package.Workbook.Worksheets.Add(sheetName);

        if (rows.Count > 0)
        {
            var headers = rows[0].Keys.ToArray();
            for (var i = 0; i < headers.Length; i++)
            {
                sheet.Cells[1, i + 1].Value = headers[i];
            }

            for (var rowIndex = 0; rowIndex < rows.Count; rowIndex++)
            {
                for (var colIndex = 0; colIndex < headers.Length; colIndex++)
                {
                    sheet.Cells[rowIndex + 2, colIndex + 1].Value = rows[rowIndex][headers[colIndex]];
                }
            }
        }

        Directory.CreateDirectory(Path.GetDirectoryName(filePath) ?? ".");
        package.SaveAs(new FileInfo(filePath));
    }
}

/// <summary>
/// 图表数据点。
/// </summary>
public sealed record ChartPoint(double X, double Y);

/// <summary>
/// 图表工具，当前提供趋势数据标准化，UI层可绑定 ScottPlot 渲染。
/// </summary>
public sealed class ChartDataTool
{
    public IReadOnlyList<ChartPoint> BuildTrend(IEnumerable<double> values)
    {
        return values.Select((value, index) => new ChartPoint(index, value)).ToArray();
    }
}

/// <summary>
/// 故障仿真场景。
/// </summary>
public sealed record FaultScenario(string Code, string Description, TimeSpan Duration);

/// <summary>
/// 故障仿真基类。
/// </summary>
public abstract class FaultSimulatorBase
{
    public abstract Task StartAsync(FaultScenario scenario, CancellationToken cancellationToken = default);

    public abstract Task StopAsync(string scenarioCode, CancellationToken cancellationToken = default);
}

/// <summary>
/// 看门狗状态。
/// </summary>
public sealed record WatchdogStatus(string Name, bool IsHealthy, string Message, DateTimeOffset CheckedAt);

/// <summary>
/// 看门狗监控接口。
/// </summary>
public interface IWatchdogMonitor
{
    Task<WatchdogStatus> CheckAsync(CancellationToken cancellationToken = default);
}

/// <summary>
/// 周期心跳看门狗。
/// </summary>
public sealed class HeartbeatWatchdogMonitor : IWatchdogMonitor
{
    private readonly string _name;
    private readonly Func<bool> _heartbeatReader;

    public HeartbeatWatchdogMonitor(string name, Func<bool> heartbeatReader)
    {
        _name = name;
        _heartbeatReader = heartbeatReader;
    }

    public Task<WatchdogStatus> CheckAsync(CancellationToken cancellationToken = default)
    {
        var healthy = _heartbeatReader();
        return Task.FromResult(new WatchdogStatus(_name, healthy, healthy ? "心跳正常" : "心跳异常", DateTimeOffset.Now));
    }
}

/// <summary>
/// 离线 NuGet 工具参数。
/// </summary>
public sealed record OfflineNuGetExportOptions(string ProjectRoot, string OutputDirectory, IReadOnlyList<string> PackageIds);

/// <summary>
/// 离线 NuGet 工具命令生成器，真正下载动作由 Tools 脚本执行。
/// </summary>
public sealed class OfflineNuGetTool
{
    public string BuildExportCommand(OfflineNuGetExportOptions options)
    {
        var script = Path.Combine(options.ProjectRoot, "Tools", "ExportOfflineNuGet.ps1");
        return $"powershell -NoProfile -ExecutionPolicy Bypass -File \"{script}\" -ProjectRoot \"{options.ProjectRoot}\" -OutputDir \"{options.OutputDirectory}\" -IncludeFallbackDemoPackages";
    }
}

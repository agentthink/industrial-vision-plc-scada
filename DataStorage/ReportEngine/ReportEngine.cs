using DataStorage.DBCore;
using Microsoft.EntityFrameworkCore;
using NPOI.SS.UserModel;
using NPOI.XSSF.UserModel;

namespace DataStorage.ReportEngine;

public sealed record ReportFilter(string? BatchNo, DateTimeOffset? StartTime, DateTimeOffset? EndTime, string? ProductModel);

public sealed record YieldPoint(DateTimeOffset Time, int Total, int Ok, int Ng, double YieldRate);

public sealed record DefectStat(string DefectName, int Count, double Ratio);

public sealed record BarPoint(string Name, int Value);

public sealed record ParetoPoint(string DefectName, int Count, double CumulativeRatio);

public sealed record ReportSummary(int Total, int Ok, int Ng, double YieldRate, IReadOnlyList<YieldPoint> YieldCurve, IReadOnlyList<DefectStat> DefectPie, IReadOnlyList<BarPoint> DefectBar, IReadOnlyList<ParetoPoint> Pareto);

public interface IReportTemplateProvider
{
    string ResolveTemplate(string templateName);
}

public sealed class FileReportTemplateProvider : IReportTemplateProvider
{
    private readonly string _templateRoot;

    public FileReportTemplateProvider(string templateRoot)
    {
        _templateRoot = templateRoot;
    }

    public string ResolveTemplate(string templateName)
        => Path.Combine(_templateRoot, $"{templateName}.json");
}

public sealed class ReportStatisticsService
{
    private readonly DbHelperBase _helper;

    public ReportStatisticsService(DbHelperBase helper)
    {
        _helper = helper;
    }

    public Task<ReportSummary> BuildAsync(ReportFilter filter, CancellationToken cancellationToken = default)
        => _helper.ExecuteReadAsync(async context =>
        {
            var query = context.ProductionInspectionRecords
                .Include(x => x.DefectCategory)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(filter.BatchNo))
            {
                query = query.Where(x => x.BatchNo == filter.BatchNo);
            }

            if (!string.IsNullOrWhiteSpace(filter.ProductModel))
            {
                query = query.Where(x => x.ProductModel == filter.ProductModel);
            }

            var records = (await query.ToListAsync(cancellationToken))
                .Where(x => filter.StartTime is null || x.InspectedAt >= filter.StartTime)
                .Where(x => filter.EndTime is null || x.InspectedAt <= filter.EndTime)
                .OrderBy(x => x.InspectedAt)
                .ToList();
            var total = records.Count;
            var ok = records.Count(x => x.IsOk);
            var ng = total - ok;
            var yield = total == 0 ? 0 : ok * 100d / total;

            var curve = records
                .GroupBy(x => new DateTimeOffset(x.InspectedAt.Year, x.InspectedAt.Month, x.InspectedAt.Day, x.InspectedAt.Hour, x.InspectedAt.Minute, 0, x.InspectedAt.Offset))
                .Select(g =>
                {
                    var gTotal = g.Count();
                    var gOk = g.Count(x => x.IsOk);
                    return new YieldPoint(g.Key, gTotal, gOk, gTotal - gOk, gTotal == 0 ? 0 : gOk * 100d / gTotal);
                })
                .ToArray();

            var defectGroups = records
                .Where(x => !x.IsOk)
                .GroupBy(x => x.DefectCategory?.Name ?? "未知缺陷")
                .OrderByDescending(g => g.Count())
                .ToArray();

            var defectPie = defectGroups
                .Select(g => new DefectStat(g.Key, g.Count(), ng == 0 ? 0 : g.Count() * 100d / ng))
                .ToArray();

            var defectBar = defectPie.Select(x => new BarPoint(x.DefectName, x.Count)).ToArray();

            var cumulative = 0;
            var pareto = defectGroups.Select(g =>
            {
                cumulative += g.Count();
                return new ParetoPoint(g.Key, g.Count(), ng == 0 ? 0 : cumulative * 100d / ng);
            }).ToArray();

            return new ReportSummary(total, ok, ng, yield, curve, defectPie, defectBar, pareto);
        }, cancellationToken);
}

public sealed class ReportExcelExporter
{
    public void Export(string filePath, ReportSummary summary, ReportFilter filter)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(filePath)!);
        IWorkbook workbook = new XSSFWorkbook();
        var sheet = workbook.CreateSheet("VisionPLC Report");

        CreateRow(sheet, 0, "批次号", filter.BatchNo ?? "ALL", "产品型号", filter.ProductModel ?? "ALL");
        CreateRow(sheet, 1, "总产量", summary.Total, "OK数量", summary.Ok, "NG数量", summary.Ng, "实时良率", $"{summary.YieldRate:F2}%");
        CreateRow(sheet, 3, "时间", "产量", "OK", "NG", "良率");

        var row = 4;
        foreach (var point in summary.YieldCurve)
        {
            CreateRow(sheet, row++, point.Time.LocalDateTime.ToString("yyyy-MM-dd HH:mm"), point.Total, point.Ok, point.Ng, $"{point.YieldRate:F2}%");
        }

        row += 2;
        CreateRow(sheet, row++, "TOP缺陷", "数量", "占比", "累计占比");
        for (var i = 0; i < summary.Pareto.Count; i++)
        {
            var pareto = summary.Pareto[i];
            CreateRow(sheet, row++, pareto.DefectName, pareto.Count, summary.DefectPie.ElementAtOrDefault(i)?.Ratio.ToString("F2") + "%", $"{pareto.CumulativeRatio:F2}%");
        }

        for (var i = 0; i < 8; i++)
        {
            sheet.AutoSizeColumn(i);
        }

        using var stream = File.Create(filePath);
        workbook.Write(stream);
    }

    private static void CreateRow(ISheet sheet, int rowIndex, params object?[] values)
    {
        var row = sheet.CreateRow(rowIndex);
        for (var i = 0; i < values.Length; i++)
        {
            row.CreateCell(i).SetCellValue(values[i]?.ToString() ?? "");
        }
    }
}

public sealed class ScheduledReportExportService
{
    private readonly ReportStatisticsService _statistics;
    private readonly ReportExcelExporter _exporter;

    public ScheduledReportExportService(ReportStatisticsService statistics, ReportExcelExporter exporter)
    {
        _statistics = statistics;
        _exporter = exporter;
    }

    public async Task<string> ExportOnceAsync(string sharedFolder, ReportFilter filter, CancellationToken cancellationToken = default)
    {
        Directory.CreateDirectory(sharedFolder);
        var summary = await _statistics.BuildAsync(filter, cancellationToken);
        var file = Path.Combine(sharedFolder, $"VisionPLC_Report_{DateTime.Now:yyyyMMddHHmmss}.xlsx");
        _exporter.Export(file, summary, filter);
        return file;
    }
}

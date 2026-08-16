using DataStorage.DBCore;
using DataStorage.MesClient;
using DataStorage.ReportEngine;
using DataStorage.VersionControl;
using Microsoft.EntityFrameworkCore;
using NPOI.XSSF.UserModel;

namespace DataStorage.UnitTest;

public sealed class DataStorageModuleTests
{
    [Fact(DisplayName = "MysqlHelperConnectionSmokeTest")]
    public async Task MysqlHelperConnectionSmokeTest()
    {
        var helper = new MysqlHelper(new DatabaseOptions(
            DatabaseProvider.MySQL,
            "Server=127.0.0.1;Port=3306;Uid=root;Pwd=12345678;Connection Timeout=3;",
            "mysql",
            Path.Combine(Path.GetTempPath(), "VisionPLC_DataStorage_MysqlBackup")));

        Assert.True(await helper.TestConnectionAsync());
    }

    [Fact(DisplayName = "DatabaseReadWriteConcurrencyBackupRestoreTest")]
    public async Task DatabaseReadWriteConcurrencyBackupRestoreTest()
    {
        var options = CreateOptions();
        var helper = new SqliteHelper(options);
        await helper.InitializeAsync();
        Assert.True(await helper.TestConnectionAsync());

        var repository = new DataRepository(helper);
        await new VirtualInspectionSimulator(repository).GenerateAsync(100);

        var tasks = Enumerable.Range(101, 30).Select(i => repository.AddInspectionAsync(new ProductionInspectionRecord
        {
            WorkOrderNo = "WO-CONCURRENT",
            ProductSn = $"SN-C-{i:000}",
            ProductModel = "SMT-A",
            BatchNo = "BATCH-C",
            IsOk = i % 4 != 0,
            OperatorAccount = "operator",
            StationCode = "ST01",
            InspectedAt = DateTimeOffset.Now
        }));
        await Task.WhenAll(tasks);

        var trace = await repository.TraceAsync(new TraceQuery("WO-20260629", null, null, null));
        Assert.Equal(100, trace.Count);
        Assert.All(trace, x =>
        {
            Assert.False(string.IsNullOrWhiteSpace(x.OperatorAccount));
            Assert.False(string.IsNullOrWhiteSpace(x.ProductSn));
            Assert.True(x.InspectedAt <= DateTimeOffset.Now);
        });

        var backup = await new BackupService(options).BackupAsync();
        Assert.True(File.Exists(backup));
        Assert.True(new FileInfo(backup).Length > 0);

        await helper.ExecuteNonQueryAsync("DELETE FROM ProductionInspectionRecords");
        Assert.Empty(await repository.TraceAsync(new TraceQuery("WO-20260629", null, null, null)));
        await new BackupService(options).RestoreAsync(backup);

        var restoredHelper = new SqliteHelper(options);
        var restoredRepository = new DataRepository(restoredHelper);
        Assert.Equal(100, (await restoredRepository.TraceAsync(new TraceQuery("WO-20260629", null, null, null))).Count);
    }

    [Fact(DisplayName = "ReportFilterStatisticsExcelExportTest")]
    public async Task ReportFilterStatisticsExcelExportTest()
    {
        var options = CreateOptions();
        var helper = new SqliteHelper(options);
        await helper.InitializeAsync();
        await new VirtualInspectionSimulator(new DataRepository(helper)).GenerateAsync(100);

        var statistics = new ReportStatisticsService(helper);
        var filter = new ReportFilter("BATCH-1", DateTimeOffset.Now.AddHours(-1), DateTimeOffset.Now.AddHours(1), null);
        var summary = await statistics.BuildAsync(filter);

        Assert.True(summary.Total > 0);
        Assert.True(summary.YieldRate > 0);
        Assert.NotEmpty(summary.YieldCurve);
        Assert.NotEmpty(summary.DefectBar);

        var exportPath = Path.Combine(Path.GetTempPath(), "VisionPLC_DataStorage_Report.xlsx");
        new ReportExcelExporter().Export(exportPath, summary, filter);
        Assert.True(File.Exists(exportPath));

        using var stream = File.OpenRead(exportPath);
        var workbook = new XSSFWorkbook(stream);
        var sheet = workbook.GetSheetAt(0);
        Assert.Contains("批次号", sheet.GetRow(0).GetCell(0).StringCellValue);
        Assert.Contains("实时良率", sheet.GetRow(1).GetCell(6).StringCellValue);
    }

    [Fact(DisplayName = "MesNormalOfflineCacheFlushSimulationTest")]
    public async Task MesNormalOfflineCacheFlushSimulationTest()
    {
        var options = CreateOptions();
        var helper = new SqliteHelper(options);
        await helper.InitializeAsync();

        await using var server = new SimulatedMesServer();
        await server.StartAsync(port: 5109);

        var client = new MesHttpClient(new HttpClient(), helper, new MesClientOptions(new Uri($"{server.Url}/api/mes/inspection"), TimeSpan.FromSeconds(3), 3));
        var payload = new MesPayload("WO-MES", "SN-MES-001", true, "", "ST01", "Running", DateTimeOffset.Now);
        var online = await client.ReportAsync(payload);
        Assert.True(online.Success);
        Assert.Single(server.Received);

        var offlineClient = new MesHttpClient(new HttpClient(), helper, new MesClientOptions(new Uri("http://127.0.0.1:59998/api/mes/inspection"), TimeSpan.FromMilliseconds(300), 3));
        var offline = await offlineClient.ReportAsync(payload with { ProductSn = "SN-MES-002" });
        Assert.False(offline.Success);

        await using (var context = CreateContext(options))
        {
            Assert.Single(await context.MesOutboxMessages.Where(x => !x.Sent).ToListAsync());
        }

        var sent = await client.FlushCachedAsync();
        Assert.Equal(1, sent);
        Assert.Equal(2, server.Received.Count);
    }

    [Fact(DisplayName = "VersionFeatureBoundaryTest")]
    public void VersionFeatureBoundaryTest()
    {
        var service = new VersionFeatureService();
        var light = service.Resolve(DemoVersion.Light);
        var standard = service.Resolve(DemoVersion.Standard);
        var highEnd = service.Resolve(DemoVersion.HighEnd);

        Assert.True(light.EnableSQLite);
        Assert.False(light.EnableMes);
        Assert.False(light.EnableAutoBackup);
        Assert.True(standard.EnableMes);
        Assert.False(standard.EnableWebDashboard);
        Assert.True(highEnd.EnableWebDashboard);
        Assert.Throws<NotSupportedException>(() => service.EnsureEnabled(light, x => x.EnableMes, "MES对接"));
    }

    private static DatabaseOptions CreateOptions()
    {
        var root = Path.Combine(Path.GetTempPath(), "VisionPLC_DataStorage_Tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        return new DatabaseOptions(
            DatabaseProvider.SQLite,
            Path.Combine(root, "visionplc_test.db"),
            "visionplc_test",
            Path.Combine(root, "Backup"));
    }

    private static VisionDataContext CreateContext(DatabaseOptions options)
    {
        var builder = new DbContextOptionsBuilder<VisionDataContext>();
        builder.UseSqlite($"Data Source={options.ConnectionString}");
        return new VisionDataContext(builder.Options);
    }
}

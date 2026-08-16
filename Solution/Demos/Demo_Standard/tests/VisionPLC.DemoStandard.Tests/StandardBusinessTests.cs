using System.Net;
using VisionPLC.CommonCore.BusinessCommon;
using VisionPLC.CommonCore.DataStorage;
using VisionPLC.DemoStandard.Core;

namespace VisionPLC.DemoStandard.Tests;

public sealed class StandardBusinessTests
{
    [Fact]
    public void PermissionService_CanSeparateThreeRoles()
    {
        var service = new StandardPermissionService(new AccountInitializer().CreateDefaultAccounts());

        var operatorUser = service.Login("operator").User!;
        var technicianUser = service.Login("technician").User!;
        var adminUser = service.Login("admin").User!;

        Assert.True(service.HasPermission(operatorUser, StandardRole.Operator));
        Assert.False(service.HasPermission(operatorUser, StandardRole.Technician));
        Assert.True(service.HasPermission(technicianUser, StandardRole.Technician));
        Assert.False(service.HasPermission(technicianUser, StandardRole.Administrator));
        Assert.True(service.HasPermission(adminUser, StandardRole.Administrator));
    }

    [Fact]
    public async Task MesReportService_CanPostInspectionPayload()
    {
        using var httpClient = new HttpClient(new FakeMesHandler(HttpStatusCode.OK))
        {
            BaseAddress = new Uri("http://127.0.0.1")
        };
        var service = new MesHttpReportService(httpClient, new MesConfiguration("/api/inspection", true, "LINE-01"));

        var result = await service.ReportAsync(new MesInspectionPayload("T001", "P001", true, 0, DateTimeOffset.Now));

        Assert.True(result.Success);
        Assert.Equal("MES 上报成功", result.Message);
    }

    [Fact]
    public void AlarmService_CanRaiseRecoverAndExportAnnualRows()
    {
        var service = new StandardAlarmService();

        service.Raise("ALM-001", AlarmLevel.Critical, "PLC 通信中断", "PLC-1");
        var recovered = service.Recover("ALM-001");
        var rows = service.BuildAnnualExportRows(DateTime.Now.Year);

        Assert.True(recovered);
        Assert.Single(rows);
        Assert.Equal("已恢复", rows[0]["状态"]);
    }

    [Fact]
    public void DualDatabaseBackupService_CanBuildPrimaryAndArchivePlans()
    {
        var backupDirectory = Path.Combine(Path.GetTempPath(), "VisionPLC_DemoStandard_Backup_Test");
        var service = new DualDatabaseBackupService();

        var plans = service.BuildPlans(new DualDatabaseBackupOptions(
            new MySqlBackupOptions("mysqldump", "127.0.0.1", 3306, "root", "12345678", "visionplc_standard", backupDirectory),
            new MySqlBackupOptions("mysqldump", "127.0.0.1", 3306, "root", "12345678", "visionplc_standard_archive", backupDirectory)));

        Assert.Equal(2, plans.Count);
        Assert.Contains(plans, x => x.DatabaseName == "visionplc_standard");
        Assert.Contains(plans, x => x.DatabaseName == "visionplc_standard_archive");
        Assert.All(plans, x => Assert.Contains("--single-transaction", x.Arguments));
    }

    [Fact]
    public async Task DatabaseInitializer_CanBuildFullSchemaFlow()
    {
        var serverExecutor = new FakeDatabaseExecutor();
        var databaseExecutor = new FakeDatabaseExecutor();
        var initializer = new StandardDatabaseInitializer(serverExecutor, databaseExecutor);

        await initializer.InitializeAsync();

        Assert.Contains(serverExecutor.ExecutedSql, x => x.Contains("visionplc_standard", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(serverExecutor.ExecutedSql, x => x.Contains("visionplc_standard_archive", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(databaseExecutor.ExecutedSql, x => x.Contains("CREATE TABLE IF NOT EXISTS Users", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(databaseExecutor.ExecutedSql, x => x.Contains("INSERT INTO Users", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task VirtualSimulationService_CanRunPlcCameraVisionCycle()
    {
        await using var service = new StandardVirtualSimulationService();

        var result = await service.RunOneCycleAsync("STD");

        Assert.True(service.IsStarted);
        Assert.StartsWith("STD", result.TraceId);
        Assert.Equal("PLC-虚拟进料站", result.PlcStationName);
        Assert.False(string.IsNullOrWhiteSpace(result.CameraSource));
        Assert.True(result.CycleTimeMilliseconds > 0);
    }

    private sealed class FakeMesHandler : HttpMessageHandler
    {
        private readonly HttpStatusCode _statusCode;

        public FakeMesHandler(HttpStatusCode statusCode)
        {
            _statusCode = statusCode;
        }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            return Task.FromResult(new HttpResponseMessage(_statusCode));
        }
    }

    private sealed class FakeDatabaseExecutor : IDatabaseExecutor
    {
        public List<string> ExecutedSql { get; } = [];

        public Task<int> ExecuteNonQueryAsync(string sql, IReadOnlyDictionary<string, object?>? parameters = null, CancellationToken cancellationToken = default)
        {
            ExecutedSql.Add(sql);
            return Task.FromResult(1);
        }

        public Task<IReadOnlyList<IReadOnlyDictionary<string, object?>>> QueryAsync(string sql, IReadOnlyDictionary<string, object?>? parameters = null, CancellationToken cancellationToken = default)
        {
            return Task.FromResult<IReadOnlyList<IReadOnlyDictionary<string, object?>>>([]);
        }
    }
}

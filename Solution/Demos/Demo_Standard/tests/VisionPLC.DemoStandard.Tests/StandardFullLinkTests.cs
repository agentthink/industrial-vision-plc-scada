using System.Net;
using VisionPLC.CommonCore.BusinessCommon;
using VisionPLC.CommonCore.DataStorage;
using VisionPLC.CommonCore.Tools;
using VisionPLC.DemoStandard.Core;

namespace VisionPLC.DemoStandard.Tests;

public sealed class StandardFullLinkTests
{
    [Fact(DisplayName = "FullLink_StandardAllFeatureTest")]
    public async Task FullLink_StandardAllFeatureTest()
    {
        var rootPath = FindRepositoryRoot();
        var xmlPath = Path.Combine(rootPath, "CommonCore", "Drivers", "PlcDriver", "Config", "ModbusSlaveConfig.xml");
        var imageRoot = Path.Combine(rootPath, "CommonCore", "VisionEngine", "SimResource");
        var modelPath = Path.Combine(rootPath, "CommonCore", "VisionEngine", "Models", "Onnx", "yolo_defect.onnx");
        var backupModelPath = Path.Combine(rootPath, "CommonCore", "VisionEngine", "BackupModel", "backup_yolo.onnx");

        Assert.True(File.Exists(xmlPath), $"Modbus XML not found: {xmlPath}");
        Assert.True(Directory.EnumerateFiles(imageRoot, "*.*", SearchOption.AllDirectories)
            .Count(IsImageFile) >= 40);
        Assert.True(new FileInfo(modelPath).Length > 0, $"ONNX model not found: {modelPath}");
        Assert.True(new FileInfo(backupModelPath).Length > 0, $"Backup ONNX model not found: {backupModelPath}");

        await using var simulation = new StandardVirtualSimulationService();
        var cycle = await simulation.RunOneCycleAsync("STD");

        Assert.True(simulation.IsStarted);
        Assert.StartsWith("STD", cycle.TraceId, StringComparison.OrdinalIgnoreCase);
        Assert.True(cycle.CycleTimeMilliseconds > 0);
        Assert.True(cycle.DefectCode >= 0);
        Assert.True(cycle.WidthMillimeter > 0);
        Assert.True(cycle.HeightMillimeter > 0);

        await using var plcService = new StandardPlcCommunicationService();
        await plcService.RegisterDefaultStationsAsync();
        Assert.Contains("PLC-Infeed", plcService.StationNames);
        Assert.Contains("PLC-Outfeed", plcService.StationNames);
        Assert.NotEmpty(plcService.BuildStationRows());
        Assert.NotEmpty(plcService.BuildCacheRows());

        var permission = new StandardPermissionService(new AccountInitializer().CreateDefaultAccounts());
        var admin = permission.Login("admin").User!;
        Assert.True(permission.HasPermission(admin, StandardRole.Administrator));

        var auditWriter = new InMemoryAuditWriter();
        await new StandardAuditService(auditWriter).WriteAsync(admin, "FULL_LINK", "Standard full link simulation accepted");
        Assert.Single(auditWriter.Records);

        var alarm = new StandardAlarmService();
        alarm.Raise("E-STOP", AlarmLevel.Critical, "Emergency stop simulation", "PLC-Infeed");
        Assert.True(alarm.Recover("E-STOP"));
        Assert.Single(alarm.BuildAnnualExportRows(DateTime.Now.Year));

        var recipeService = new RecipeManagementService();
        recipeService.Save(new StandardRecipe("R-STD", "P-001", "Standard Product", modelPath, 0.55f, 1, 20, true));
        Assert.Equal(modelPath, recipeService.GetRequired("R-STD").ModelPath);

        var pareto = new ParetoReportService().Build(["Scratch", "Scratch", "Crack"]);
        Assert.Equal("Scratch", pareto[0].DefectName);

        using var httpClient = new HttpClient(new FakeMesHandler(HttpStatusCode.OK))
        {
            BaseAddress = new Uri("http://127.0.0.1")
        };
        var mes = new MesHttpReportService(httpClient, new MesConfiguration("/api/inspection", true, "LINE-STD"));
        var mesResult = await mes.ReportAsync(new MesInspectionPayload(cycle.TraceId, "P-001", cycle.IsOk, cycle.DefectCode, DateTimeOffset.Now));
        Assert.True(mesResult.Success);

        var fault = new StandardFaultSimulationService();
        await fault.StartAsync(new FaultScenario("NET-OFF", "Network disconnect simulation", TimeSpan.FromSeconds(1)));
        Assert.Contains(fault.States, x => x.Code == "NET-OFF" && x.IsActive);
        await fault.StopAsync("NET-OFF");
        Assert.Contains(fault.States, x => x.Code == "NET-OFF" && !x.IsActive);

        var backup = new DualDatabaseBackupService();
        var plans = backup.BuildPlans(new DualDatabaseBackupOptions(
            new MySqlBackupOptions("mysqldump", "127.0.0.1", 3306, "root", "12345678", "visionplc_standard", Path.GetTempPath()),
            new MySqlBackupOptions("mysqldump", "127.0.0.1", 3306, "root", "12345678", "visionplc_standard_archive", Path.GetTempPath())));
        Assert.Equal(2, plans.Count);
    }

    private static string FindRepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            if (File.Exists(Path.Combine(directory.FullName, "VisionPLC.Fusion.sln")))
            {
                return directory.FullName;
            }

            directory = directory.Parent;
        }

        throw new DirectoryNotFoundException("Cannot locate VisionPLC.Fusion.sln from test output directory.");
    }

    private static bool IsImageFile(string path)
    {
        var extension = Path.GetExtension(path);
        return extension.Equals(".png", StringComparison.OrdinalIgnoreCase)
            || extension.Equals(".jpg", StringComparison.OrdinalIgnoreCase)
            || extension.Equals(".jpeg", StringComparison.OrdinalIgnoreCase)
            || extension.Equals(".bmp", StringComparison.OrdinalIgnoreCase);
    }

    private sealed class FakeMesHandler : HttpMessageHandler
    {
        private readonly HttpStatusCode _statusCode;

        public FakeMesHandler(HttpStatusCode statusCode)
        {
            _statusCode = statusCode;
        }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            => Task.FromResult(new HttpResponseMessage(_statusCode));
    }
}

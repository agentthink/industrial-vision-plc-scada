using System.Net.Http.Json;
using VisionPLC.CommonCore.BusinessCommon;
using VisionPLC.CommonCore.DataStorage;
using VisionPLC.CommonCore.Drivers.PlcDriver;
using VisionPLC.CommonCore.Drivers.VisionCaptureDriver;
using VisionPLC.CommonCore.Tools;
using VisionPLC.CommonCore.VisionEngine;

namespace VisionPLC.DemoStandard.Core;

/// <summary>
/// 商用标准版岗位角色。
/// </summary>
public enum StandardRole
{
    Operator = 1,
    Technician = 2,
    Administrator = 3
}

/// <summary>
/// 登录账号模型。
/// </summary>
public sealed record UserAccount(string Account, string DisplayName, StandardRole Role, bool IsEnabled = true);

/// <summary>
/// 登录结果。
/// </summary>
public sealed record LoginResult(bool Success, UserAccount? User, string Message);

/// <summary>
/// 标准版默认账号初始化。
/// </summary>
public sealed class AccountInitializer
{
    public IReadOnlyList<UserAccount> CreateDefaultAccounts()
    {
        return
        [
            new UserAccount("operator", "苏晓岚", StandardRole.Operator),
            new UserAccount("technician", "周明远", StandardRole.Technician),
            new UserAccount("admin", "林启航", StandardRole.Administrator)
        ];
    }
}

/// <summary>
/// 登录与三级权限校验服务。
/// </summary>
public sealed class StandardPermissionService
{
    private readonly Dictionary<string, UserAccount> _accounts;

    public StandardPermissionService(IEnumerable<UserAccount> accounts)
    {
        _accounts = accounts.ToDictionary(x => x.Account, StringComparer.OrdinalIgnoreCase);
    }

    public LoginResult Login(string account)
    {
        if (!_accounts.TryGetValue(account, out var user) || !user.IsEnabled)
        {
            return new LoginResult(false, null, "账号不存在或已停用");
        }

        return new LoginResult(true, user, "登录成功");
    }

    public bool HasPermission(UserAccount user, StandardRole requiredRole)
    {
        var checker = new DefaultPermissionChecker();
        return checker.HasPermission(
            new PermissionContext(user.Account, ToCommonLevel(user.Role), "DemoStandard"),
            ToCommonLevel(requiredRole));
    }

    private static PermissionLevel ToCommonLevel(StandardRole role)
    {
        return role switch
        {
            StandardRole.Operator => PermissionLevel.Operator,
            StandardRole.Technician => PermissionLevel.Engineer,
            StandardRole.Administrator => PermissionLevel.Administrator,
            _ => PermissionLevel.Operator
        };
    }
}

/// <summary>
/// 操作审计服务。
/// </summary>
public sealed class StandardAuditService
{
    private readonly IAuditWriter _auditWriter;

    public StandardAuditService(IAuditWriter auditWriter)
    {
        _auditWriter = auditWriter;
    }

    public Task WriteAsync(UserAccount user, string operationCode, string description, CancellationToken cancellationToken = default)
    {
        return _auditWriter.WriteAsync(new AuditRecord(user.Account, operationCode, description, DateTimeOffset.Now), cancellationToken);
    }
}

/// <summary>
/// 分级报警记录。
/// </summary>
public sealed record StandardAlarm(
    string Code,
    AlarmLevel Level,
    string Message,
    string Source,
    DateTimeOffset OccurredAt,
    DateTimeOffset? RecoveredAt = null)
{
    public bool IsRecovered => RecoveredAt.HasValue;
}

/// <summary>
/// 分级报警服务。
/// </summary>
public sealed class StandardAlarmService
{
    private readonly List<StandardAlarm> _alarms = [];

    public IReadOnlyList<StandardAlarm> Alarms => _alarms.AsReadOnly();

    public StandardAlarm Raise(string code, AlarmLevel level, string message, string source)
    {
        var alarm = new StandardAlarm(code, level, message, source, DateTimeOffset.Now);
        _alarms.Add(alarm);
        return alarm;
    }

    public bool Recover(string code)
    {
        var index = _alarms.FindLastIndex(x => x.Code.Equals(code, StringComparison.OrdinalIgnoreCase) && !x.IsRecovered);
        if (index < 0)
        {
            return false;
        }

        _alarms[index] = _alarms[index] with { RecoveredAt = DateTimeOffset.Now };
        return true;
    }

    public IReadOnlyList<IReadOnlyDictionary<string, object?>> BuildAnnualExportRows(int year)
    {
        return _alarms
            .Where(x => x.OccurredAt.Year == year)
            .Select(x => new Dictionary<string, object?>
            {
                ["报警代码"] = x.Code,
                ["等级"] = x.Level.ToString(),
                ["来源"] = x.Source,
                ["内容"] = x.Message,
                ["发生时间"] = x.OccurredAt.LocalDateTime,
                ["恢复时间"] = x.RecoveredAt?.LocalDateTime,
                ["状态"] = x.IsRecovered ? "已恢复" : "未恢复"
            } as IReadOnlyDictionary<string, object?>)
            .ToArray();
    }
}

/// <summary>
/// PLC 站点配置。
/// </summary>
public sealed record PlcStationConfig(string StationName, PlcProtocol Protocol, string Host, int Port, int StationNumber);

/// <summary>
/// 多 PLC 站点管理服务。
/// </summary>
public sealed class MultiPlcStationService
{
    private readonly Dictionary<string, IPlcDriver> _drivers = new(StringComparer.OrdinalIgnoreCase);

    public IReadOnlyCollection<string> StationNames => _drivers.Keys.ToArray();

    public async Task RegisterInMemoryStationAsync(PlcStationConfig config, CancellationToken cancellationToken = default)
    {
        var driver = new InMemoryPlcDriver();
        await driver.ConnectAsync(new PlcConnectionOptions(config.Protocol, config.Host, config.Port, config.StationNumber), cancellationToken);
        _drivers[config.StationName] = driver;
    }

    public IPlcDriver GetRequired(string stationName)
    {
        return _drivers.TryGetValue(stationName, out var driver)
            ? driver
            : throw new KeyNotFoundException($"PLC 站点不存在：{stationName}");
    }
}

/// <summary>
/// MES 上报配置。
/// </summary>
public sealed record MesConfiguration(string Endpoint, bool Enabled, string LineCode);

/// <summary>
/// MES 检测结果载荷。
/// </summary>
public sealed record MesInspectionPayload(string TraceId, string ProductCode, bool IsOk, int DefectCode, DateTimeOffset FinishedAt);

/// <summary>
/// MES 上报结果。
/// </summary>
public sealed record MesReportResult(bool Success, string Message);

/// <summary>
/// MES HTTP 上报服务。
/// </summary>
public sealed class MesHttpReportService
{
    private readonly HttpClient _httpClient;
    private readonly MesConfiguration _configuration;

    public MesHttpReportService(HttpClient httpClient, MesConfiguration configuration)
    {
        _httpClient = httpClient;
        _configuration = configuration;
    }

    public async Task<MesReportResult> ReportAsync(MesInspectionPayload payload, CancellationToken cancellationToken = default)
    {
        if (!_configuration.Enabled)
        {
            return new MesReportResult(true, "MES 未启用，已跳过上报");
        }

        var body = new
        {
            _configuration.LineCode,
            payload.TraceId,
            payload.ProductCode,
            payload.IsOk,
            payload.DefectCode,
            FinishedAt = payload.FinishedAt
        };

        using var response = await _httpClient.PostAsJsonAsync(_configuration.Endpoint, body, cancellationToken);
        return response.IsSuccessStatusCode
            ? new MesReportResult(true, "MES 上报成功")
            : new MesReportResult(false, $"MES 上报失败：{(int)response.StatusCode}");
    }
}

/// <summary>
/// OCR 与尺寸测量结果。
/// </summary>
public sealed record OcrMeasurementResult(string Text, double WidthMillimeter, double HeightMillimeter, bool IsQualified);

/// <summary>
/// OCR 与尺寸测量服务，标准版预留真实算法接入点。
/// </summary>
public sealed class OcrMeasurementService
{
    public OcrMeasurementResult Measure(ImageFrame frame)
    {
        var width = Math.Round(frame.Width * 0.015, 2);
        var height = Math.Round(frame.Height * 0.015, 2);
        var text = string.IsNullOrWhiteSpace(frame.Source) ? frame.FrameId : frame.Source;
        return new OcrMeasurementResult(text, width, height, width > 0 && height > 0);
    }
}

/// <summary>
/// 标准版配方模型。
/// </summary>
public sealed record StandardRecipe(
    string RecipeId,
    string ProductCode,
    string ProductName,
    string ModelPath,
    float ConfidenceThreshold,
    double WidthLowerLimit,
    double WidthUpperLimit,
    bool MesEnabled);

/// <summary>
/// 产品配方管理服务。
/// </summary>
public sealed class RecipeManagementService
{
    private readonly Dictionary<string, StandardRecipe> _recipes = new(StringComparer.OrdinalIgnoreCase);

    public IReadOnlyList<StandardRecipe> Recipes => _recipes.Values.ToArray();

    public void Save(StandardRecipe recipe)
    {
        _recipes[recipe.RecipeId] = recipe;
    }

    public StandardRecipe GetRequired(string recipeId)
    {
        return _recipes.TryGetValue(recipeId, out var recipe)
            ? recipe
            : throw new KeyNotFoundException($"配方不存在：{recipeId}");
    }
}

/// <summary>
/// 缺陷统计项。
/// </summary>
public sealed record DefectStatistic(string DefectName, int Count, double Ratio);

/// <summary>
/// 柏拉图报表服务。
/// </summary>
public sealed class ParetoReportService
{
    public IReadOnlyList<DefectStatistic> Build(IEnumerable<string> defectNames)
    {
        var groups = defectNames
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .GroupBy(x => x)
            .Select(x => new { Name = x.Key, Count = x.Count() })
            .OrderByDescending(x => x.Count)
            .ToArray();
        var total = groups.Sum(x => x.Count);

        return groups
            .Select(x => new DefectStatistic(x.Name, x.Count, total == 0 ? 0 : Math.Round((double)x.Count / total, 4)))
            .ToArray();
    }
}

/// <summary>
/// 双数据库备份配置。
/// </summary>
public sealed record DualDatabaseBackupOptions(MySqlBackupOptions Primary, MySqlBackupOptions Archive);

/// <summary>
/// 单个备份计划。
/// </summary>
public sealed record BackupPlan(string DatabaseName, string OutputFile, string Arguments);

/// <summary>
/// 双数据库自动备份服务。
/// </summary>
public sealed class DualDatabaseBackupService
{
    private readonly DatabaseBackupService _backupService = new();

    public IReadOnlyList<BackupPlan> BuildPlans(DualDatabaseBackupOptions options)
    {
        return [BuildPlan(options.Primary), BuildPlan(options.Archive)];
    }

    private BackupPlan BuildPlan(MySqlBackupOptions options)
    {
        var outputFile = _backupService.BuildBackupFilePath(options);
        var arguments = _backupService.BuildMySqlDumpArguments(options, outputFile);
        return new BackupPlan(options.DatabaseName, outputFile, arguments);
    }
}

/// <summary>
/// 故障仿真状态。
/// </summary>
public sealed record FaultSimulationState(string Code, string Description, bool IsActive, DateTimeOffset ChangedAt);

/// <summary>
/// 独立故障仿真服务。
/// </summary>
public sealed class StandardFaultSimulationService : FaultSimulatorBase
{
    private readonly Dictionary<string, FaultSimulationState> _states = new(StringComparer.OrdinalIgnoreCase);

    public IReadOnlyList<FaultSimulationState> States => _states.Values.ToArray();

    public override Task StartAsync(FaultScenario scenario, CancellationToken cancellationToken = default)
    {
        _states[scenario.Code] = new FaultSimulationState(scenario.Code, scenario.Description, true, DateTimeOffset.Now);
        return Task.CompletedTask;
    }

    public override Task StopAsync(string scenarioCode, CancellationToken cancellationToken = default)
    {
        if (_states.TryGetValue(scenarioCode, out var state))
        {
            _states[scenarioCode] = state with { IsActive = false, ChangedAt = DateTimeOffset.Now };
        }

        return Task.CompletedTask;
    }
}

/// <summary>
/// 图片自动清理结果。
/// </summary>
public sealed record ImageCleanupResult(int DeletedCount, DateTimeOffset CleanupAt);

/// <summary>
/// 图片自动清理服务。
/// </summary>
public sealed class ImageCleanupService
{
    public ImageCleanupResult Cleanup(string directory, TimeSpan retention)
    {
        if (!Directory.Exists(directory))
        {
            return new ImageCleanupResult(0, DateTimeOffset.Now);
        }

        var threshold = DateTime.Now.Subtract(retention);
        var deleted = 0;
        foreach (var file in Directory.EnumerateFiles(directory, "*.*", SearchOption.AllDirectories))
        {
            if (File.GetLastWriteTime(file) > threshold)
            {
                continue;
            }

            File.Delete(file);
            deleted++;
        }

        return new ImageCleanupResult(deleted, DateTimeOffset.Now);
    }
}

/// <summary>
/// 标准版数据库初始化服务。
/// </summary>
public sealed class StandardDatabaseInitializer
{
    private readonly IDatabaseExecutor _serverExecutor;
    private readonly IDatabaseExecutor _databaseExecutor;

    public StandardDatabaseInitializer(IDatabaseExecutor serverExecutor, IDatabaseExecutor databaseExecutor)
    {
        _serverExecutor = serverExecutor;
        _databaseExecutor = databaseExecutor;
    }

    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        await _serverExecutor.ExecuteNonQueryAsync("CREATE DATABASE IF NOT EXISTS visionplc_standard CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci;", cancellationToken: cancellationToken);
        await _serverExecutor.ExecuteNonQueryAsync("CREATE DATABASE IF NOT EXISTS visionplc_standard_archive CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci;", cancellationToken: cancellationToken);

        foreach (var sql in BuildSchemaSql())
        {
            await _databaseExecutor.ExecuteNonQueryAsync(sql, cancellationToken: cancellationToken);
        }
    }

    public IReadOnlyList<string> BuildSchemaSql()
    {
        return
        [
            """
            CREATE TABLE IF NOT EXISTS Users(
                Id BIGINT PRIMARY KEY AUTO_INCREMENT,
                Account VARCHAR(64) NOT NULL UNIQUE,
                DisplayName VARCHAR(64) NOT NULL,
                RoleName VARCHAR(32) NOT NULL,
                IsEnabled TINYINT(1) NOT NULL DEFAULT 1
            ) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;
            """,
            """
            CREATE TABLE IF NOT EXISTS Alarms(
                Id BIGINT PRIMARY KEY AUTO_INCREMENT,
                Code VARCHAR(64) NOT NULL,
                LevelName VARCHAR(32) NOT NULL,
                Message VARCHAR(255) NOT NULL,
                SourceName VARCHAR(64) NOT NULL,
                OccurredAt DATETIME(3) NOT NULL,
                RecoveredAt DATETIME(3) NULL
            ) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;
            """,
            """
            CREATE TABLE IF NOT EXISTS Recipes(
                Id BIGINT PRIMARY KEY AUTO_INCREMENT,
                RecipeId VARCHAR(64) NOT NULL UNIQUE,
                ProductCode VARCHAR(64) NOT NULL,
                ProductName VARCHAR(128) NOT NULL,
                ModelPath VARCHAR(255) NOT NULL,
                ConfidenceThreshold FLOAT NOT NULL
            ) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;
            """,
            """
            CREATE TABLE IF NOT EXISTS AuditLogs(
                Id BIGINT PRIMARY KEY AUTO_INCREMENT,
                Account VARCHAR(64) NOT NULL,
                OperationCode VARCHAR(64) NOT NULL,
                Description VARCHAR(255) NOT NULL,
                CreatedAt DATETIME(3) NOT NULL
            ) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;
            """,
            """
            INSERT INTO Users(Account, DisplayName, RoleName, IsEnabled)
            VALUES
                ('operator', '苏晓岚', 'Operator', 1),
                ('technician', '周明远', 'Technician', 1),
                ('admin', '林启航', 'Administrator', 1)
            ON DUPLICATE KEY UPDATE
                DisplayName = VALUES(DisplayName),
                RoleName = VALUES(RoleName),
                IsEnabled = VALUES(IsEnabled);
            """
        ];
    }
}

namespace DataStorage.VersionControl;

public enum DemoVersion
{
    Light,
    Standard,
    HighEnd
}

public sealed record FeatureSwitch(
    DemoVersion Version,
    bool EnableSQLite,
    bool EnableMySQL,
    bool EnableAutoBackup,
    bool EnableFullReports,
    bool EnablePareto,
    bool EnableMes,
    bool EnableExcelScheduleExport,
    bool EnableWebDashboard);

public sealed class VersionFeatureService
{
    public FeatureSwitch Resolve(DemoVersion version)
        => version switch
        {
            DemoVersion.Light => new FeatureSwitch(
                version,
                EnableSQLite: true,
                EnableMySQL: false,
                EnableAutoBackup: false,
                EnableFullReports: false,
                EnablePareto: false,
                EnableMes: false,
                EnableExcelScheduleExport: false,
                EnableWebDashboard: false),
            DemoVersion.Standard => new FeatureSwitch(
                version,
                EnableSQLite: true,
                EnableMySQL: true,
                EnableAutoBackup: true,
                EnableFullReports: true,
                EnablePareto: true,
                EnableMes: true,
                EnableExcelScheduleExport: true,
                EnableWebDashboard: false),
            DemoVersion.HighEnd => new FeatureSwitch(
                version,
                EnableSQLite: true,
                EnableMySQL: true,
                EnableAutoBackup: true,
                EnableFullReports: true,
                EnablePareto: true,
                EnableMes: true,
                EnableExcelScheduleExport: true,
                EnableWebDashboard: true),
            _ => throw new ArgumentOutOfRangeException(nameof(version), version, null)
        };

    public void EnsureEnabled(FeatureSwitch feature, Func<FeatureSwitch, bool> selector, string featureName)
    {
        if (!selector(feature))
        {
            throw new NotSupportedException($"{feature.Version} 版本未启用功能：{featureName}");
        }
    }
}

public sealed record DataStorageRuntimeConfig(
    DemoVersion Version,
    string SqlitePath,
    string MysqlConnectionString,
    string BackupPath,
    string ReportExportPath,
    string MesEndpoint,
    string WebDashboardUrl);

public static class DataStorageRuntimeConfigFactory
{
    public static DataStorageRuntimeConfig CreateDefault(string root, DemoVersion version)
    {
        Directory.CreateDirectory(root);
        return new DataStorageRuntimeConfig(
            version,
            Path.Combine(root, "visionplc_datastorage.db"),
            "Server=127.0.0.1;Port=3306;Database=visionplc_datastorage;Uid=root;Pwd=12345678;CharSet=utf8mb4;",
            Path.Combine(root, "Backup"),
            Path.Combine(root, "ReportExport"),
            "http://127.0.0.1:5099/api/mes/inspection",
            "http://127.0.0.1:5088/reports/datastorage");
    }
}

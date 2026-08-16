namespace VisionPLC.DemoStandard.WinForms;

/// <summary>
/// 标准版运行配置。
/// </summary>
internal static class AppSettings
{
    public static string ServerConnectionString =>
        Environment.GetEnvironmentVariable("VISIONPLC_STANDARD_MYSQL_SERVER")
        ?? "Server=127.0.0.1;Port=3306;Uid=root;Pwd=12345678;Allow User Variables=True;";

    public static string DatabaseConnectionString =>
        Environment.GetEnvironmentVariable("VISIONPLC_STANDARD_MYSQL")
        ?? "Server=127.0.0.1;Port=3306;Database=visionplc_standard;Uid=root;Pwd=12345678;Allow User Variables=True;";

    public static string BackupDirectory =>
        Environment.GetEnvironmentVariable("VISIONPLC_STANDARD_BACKUP")
        ?? Path.Combine(AppContext.BaseDirectory, "Backup");
}

namespace VisionPLC.DemoLight.WinForms;

/// <summary>
/// Demo_Light 运行配置，优先读取环境变量，便于现场替换数据库账号。
/// </summary>
internal static class AppSettings
{
    public const string DatabaseName = "visionplc_light";

    public static string ServerConnectionString =>
        Environment.GetEnvironmentVariable("VISIONPLC_LIGHT_MYSQL_SERVER")
        ?? "Server=127.0.0.1;Port=3306;Uid=root;Pwd=12345678;Allow User Variables=True;";

    public static string DatabaseConnectionString =>
        Environment.GetEnvironmentVariable("VISIONPLC_LIGHT_MYSQL")
        ?? $"Server=127.0.0.1;Port=3306;Database={DatabaseName};Uid=root;Pwd=12345678;Allow User Variables=True;";
}

using System.Text;
using log4net;
using log4net.Appender;
using log4net.Core;
using log4net.Layout;
using log4net.Repository.Hierarchy;

namespace ToolsCommon.Core.LogManage;

public sealed record LogContext(string OperatorName, string DeviceCode);

public sealed record LogManageOptions(string LogRoot, int RetentionDays);

public static class GlobalLog
{
    private static readonly object SyncRoot = new();
    private static ILog? _logger;
    private static LogContext _context = new("SYSTEM", "DEVICE-001");
    private static LogManageOptions _options = new(Path.Combine(AppContext.BaseDirectory, "Log"), 30);

    public static void Configure(LogManageOptions options, LogContext? context = null)
    {
        lock (SyncRoot)
        {
            _options = options;
            _context = context ?? _context;
            Directory.CreateDirectory(_options.LogRoot);

            var hierarchy = (Hierarchy)LogManager.GetRepository();
            hierarchy.Root.RemoveAllAppenders();
            hierarchy.Root.Level = Level.Info;

            var layout = new PatternLayout("%date{yyyy-MM-dd HH:mm:ss.fff} %-5level %message%newline");
            layout.ActivateOptions();

            var appender = new RollingFileAppender
            {
                Name = "ToolsCommonRollingFile",
                File = Path.Combine(_options.LogRoot, "ToolsCommon.log"),
                AppendToFile = true,
                RollingStyle = RollingFileAppender.RollingMode.Date,
                DatePattern = "'.'yyyyMMdd'.log'",
                StaticLogFileName = true,
                LockingModel = new FileAppender.MinimalLock(),
                Layout = layout,
                Encoding = Encoding.UTF8
            };
            appender.ActivateOptions();

            hierarchy.Root.AddAppender(appender);
            hierarchy.Configured = true;
            _logger = LogManager.GetLogger(typeof(GlobalLog));
        }
    }

    public static void SetContext(LogContext context) => _context = context;

    public static void Info(string detail) => Write(Level.Info, detail, null);

    public static void Warning(string detail) => Write(Level.Warn, detail, null);

    public static void Error(string detail, Exception? exception = null) => Write(Level.Error, detail, exception);

    public static void CleanupExpiredLogs()
    {
        if (!Directory.Exists(_options.LogRoot))
        {
            return;
        }

        var threshold = DateTime.Now.AddDays(-Math.Max(1, _options.RetentionDays));
        foreach (var file in Directory.EnumerateFiles(_options.LogRoot, "*.log*", SearchOption.TopDirectoryOnly))
        {
            var info = new FileInfo(file);
            if (info.LastWriteTime < threshold)
            {
                info.Delete();
            }
        }
    }

    private static void Write(Level level, string detail, Exception? exception)
    {
        if (_logger is null)
        {
            Configure(_options);
        }

        var message = $"operator={_context.OperatorName}; device={_context.DeviceCode}; timestamp={DateTimeOffset.Now:O}; detail={detail}";
        if (level == Level.Info)
        {
            _logger!.Info(message);
        }
        else if (level == Level.Warn)
        {
            _logger!.Warn(message);
        }
        else
        {
            _logger!.Error(message, exception);
        }
    }
}

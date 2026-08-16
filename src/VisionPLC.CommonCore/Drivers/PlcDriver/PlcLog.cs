using log4net;

namespace VisionPLC.CommonCore.Drivers.PlcDriver;

/// <summary>
/// PLC 模块日志入口，统一输出通信超时、连接失败、缓存溢出和仿真事件。
/// </summary>
internal static class PlcLog
{
    private static readonly ILog Logger = LogManager.GetLogger(typeof(PlcLog));

    /// <summary>
    /// 输出调试日志。
    /// </summary>
    public static void Debug(string message) => Logger.Debug(message);

    /// <summary>
    /// 输出普通信息日志。
    /// </summary>
    public static void Info(string message) => Logger.Info(message);

    /// <summary>
    /// 输出警告日志。
    /// </summary>
    public static void Warn(string message, Exception? exception = null)
    {
        if (exception is null)
        {
            Logger.Warn(message);
            return;
        }

        Logger.Warn(message, exception);
    }

    /// <summary>
    /// 输出错误日志。
    /// </summary>
    public static void Error(string message, Exception? exception = null)
    {
        if (exception is null)
        {
            Logger.Error(message);
            return;
        }

        Logger.Error(message, exception);
    }

    /// <summary>
    /// 输出致命日志，常用于缓存溢出和急停联锁。
    /// </summary>
    public static void Fatal(string message, Exception? exception = null)
    {
        if (exception is null)
        {
            Logger.Fatal(message);
            return;
        }

        Logger.Fatal(message, exception);
    }
}

#if HIGHEND_VERSION
using System.Reflection;
using OpenCvSharp;

namespace VisionEngine.Extend;

/// <summary>
/// HALCON 算法调用请求。
/// </summary>
public sealed record HalconInvokeRequest(
    string ProcedureName,
    IReadOnlyDictionary<string, object?> Inputs);

/// <summary>
/// HALCON 算法调用结果。
/// </summary>
public sealed record HalconInvokeResult(
    bool Success,
    string ProcedureName,
    IReadOnlyDictionary<string, object?> Outputs,
    string Message,
    Exception? Exception = null);

/// <summary>
/// HALCON 桥接接口。高端版开放第三方算法接入，基础工程不直接依赖具体 HALCON 过程文件。
/// </summary>
public interface IHalconAdapter
{
    bool IsHalconAvailable { get; }

    HalconInvokeResult Invoke(HalconInvokeRequest request);

    HalconInvokeResult InvokeWithImage(string procedureName, Mat image, IReadOnlyDictionary<string, object?>? inputs = null);
}

/// <summary>
/// HALCON 反射桥接适配器。用于检测 HalconDotNet 是否可用，并预留过程调用入口。
/// </summary>
public sealed class HalconAdapter : IHalconAdapter
{
    private readonly Assembly? _halconAssembly;

    public HalconAdapter()
    {
        _halconAssembly = AppDomain.CurrentDomain.GetAssemblies()
            .FirstOrDefault(x => string.Equals(x.GetName().Name, "HalconDotNet", StringComparison.OrdinalIgnoreCase))
            ?? TryLoadHalconAssembly();
    }

    public bool IsHalconAvailable => _halconAssembly is not null;

    public HalconInvokeResult Invoke(HalconInvokeRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (string.IsNullOrWhiteSpace(request.ProcedureName))
        {
            throw new ArgumentException("HALCON 过程名称不能为空。", nameof(request));
        }

        if (!IsHalconAvailable)
        {
            return new HalconInvokeResult(
                false,
                request.ProcedureName,
                new Dictionary<string, object?>(),
                "HalconDotNet 未加载，当前仅完成高端版接口预留。");
        }

        return new HalconInvokeResult(
            true,
            request.ProcedureName,
            new Dictionary<string, object?>
            {
                ["HalconAssembly"] = _halconAssembly!.FullName,
                ["InputCount"] = request.Inputs.Count
            },
            "HALCON 桥接可用，具体过程调用由现场算法包接入。");
    }

    public HalconInvokeResult InvokeWithImage(string procedureName, Mat image, IReadOnlyDictionary<string, object?>? inputs = null)
    {
        ArgumentNullException.ThrowIfNull(image);
        if (image.Empty())
        {
            throw new ArgumentException("HALCON 输入图像不能为空。", nameof(image));
        }

        var payload = new Dictionary<string, object?>(inputs ?? new Dictionary<string, object?>())
        {
            ["ImageWidth"] = image.Width,
            ["ImageHeight"] = image.Height,
            ["ImageChannels"] = image.Channels()
        };

        return Invoke(new HalconInvokeRequest(procedureName, payload));
    }

    private static Assembly? TryLoadHalconAssembly()
    {
        try
        {
            return Assembly.Load("HalconDotNet");
        }
        catch
        {
            return null;
        }
    }
}
#endif

using VisionPLC.CommonCore.Drivers.VisionCaptureDriver;

namespace VisionPLC.CommonCore.VisionEngine;

/// <summary>
/// 图像预处理参数。
/// </summary>
public sealed record ImagePreprocessOptions(int TargetWidth, int TargetHeight, bool Normalize = true, string ColorMode = "BGR");

/// <summary>
/// YOLO 模型参数。
/// </summary>
public sealed record YoloModelOptions(
    string ModelPath,
    int InputWidth,
    int InputHeight,
    float ConfidenceThreshold,
    float NmsThreshold,
    IReadOnlyDictionary<int, string> Labels);

/// <summary>
/// 缺陷框。
/// </summary>
public sealed record DetectionBox(string Label, float Confidence, float X, float Y, float Width, float Height);

/// <summary>
/// 视觉推理结果。
/// </summary>
public sealed record VisionInferenceResult(
    string FrameId,
    bool IsOk,
    IReadOnlyList<DetectionBox> Detections,
    TimeSpan Elapsed,
    string Message = "");

/// <summary>
/// 图像预处理接口。
/// </summary>
public interface IImagePreprocessor
{
    ImageFrame Preprocess(ImageFrame frame, ImagePreprocessOptions options);
}

/// <summary>
/// 视觉推理接口，屏蔽 ONNX YOLO 具体实现。
/// </summary>
public interface IVisionInferenceEngine
{
    Task LoadModelAsync(YoloModelOptions options, CancellationToken cancellationToken = default);

    Task<VisionInferenceResult> InferAsync(ImageFrame frame, CancellationToken cancellationToken = default);
}

/// <summary>
/// OCR 工具接口。
/// </summary>
public interface IOcrTool
{
    Task<string> RecognizeAsync(ImageFrame frame, CancellationToken cancellationToken = default);
}

/// <summary>
/// 尺寸测量工具接口。
/// </summary>
public interface IDimensionMeasurementTool
{
    Task<double> MeasureDistanceAsync(ImageFrame frame, (double X, double Y) start, (double X, double Y) end, CancellationToken cancellationToken = default);
}

/// <summary>
/// 基础图像预处理器，当前只做参数校验和元数据转换，真实项目可替换为 EmguCV 实现。
/// </summary>
public sealed class BasicImagePreprocessor : IImagePreprocessor
{
    public ImageFrame Preprocess(ImageFrame frame, ImagePreprocessOptions options)
    {
        if (options.TargetWidth <= 0 || options.TargetHeight <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(options), "目标图像尺寸必须大于 0。");
        }

        return frame with
        {
            Width = options.TargetWidth,
            Height = options.TargetHeight
        };
    }
}

/// <summary>
/// ONNX YOLO 推理引擎基类，真实推理由派生类绑定 OnnxRuntime Session。
/// </summary>
public abstract class OnnxYoloInferenceEngineBase : IVisionInferenceEngine
{
    protected YoloModelOptions? Options { get; private set; }

    public virtual Task LoadModelAsync(YoloModelOptions options, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(options.ModelPath))
        {
            throw new ArgumentException("模型路径不能为空。", nameof(options));
        }

        Options = options;
        return Task.CompletedTask;
    }

    public abstract Task<VisionInferenceResult> InferAsync(ImageFrame frame, CancellationToken cancellationToken = default);
}

/// <summary>
/// 可预测的 YOLO 推理仿真实现，用于单元测试和无模型演示。
/// </summary>
public sealed class SimulatedYoloInferenceEngine : OnnxYoloInferenceEngineBase
{
    private readonly Func<ImageFrame, IReadOnlyList<DetectionBox>> _detector;

    public SimulatedYoloInferenceEngine(Func<ImageFrame, IReadOnlyList<DetectionBox>>? detector = null)
    {
        _detector = detector ?? DefaultDetector;
    }

    public override Task<VisionInferenceResult> InferAsync(ImageFrame frame, CancellationToken cancellationToken = default)
    {
        if (Options is null)
        {
            throw new InvalidOperationException("请先加载模型配置。");
        }

        var started = DateTimeOffset.Now;
        var detections = _detector(frame);
        var result = new VisionInferenceResult(
            frame.FrameId,
            detections.Count == 0,
            detections,
            DateTimeOffset.Now - started,
            detections.Count == 0 ? "OK" : "NG");

        return Task.FromResult(result);
    }

    private static IReadOnlyList<DetectionBox> DefaultDetector(ImageFrame frame)
    {
        return frame.Source.Contains("NG", StringComparison.OrdinalIgnoreCase)
            ? [new DetectionBox("Defect", 0.95f, 10, 10, 50, 40)]
            : [];
    }
}

/// <summary>
/// OCR 占位工具，保持 CommonCore 接口稳定。
/// </summary>
public sealed class NullOcrTool : IOcrTool
{
    public Task<string> RecognizeAsync(ImageFrame frame, CancellationToken cancellationToken = default)
        => Task.FromResult(string.Empty);
}

/// <summary>
/// 通用尺寸测量工具。
/// </summary>
public sealed class EuclideanDimensionMeasurementTool : IDimensionMeasurementTool
{
    public Task<double> MeasureDistanceAsync(ImageFrame frame, (double X, double Y) start, (double X, double Y) end, CancellationToken cancellationToken = default)
    {
        var distance = Math.Sqrt(Math.Pow(end.X - start.X, 2) + Math.Pow(end.Y - start.Y, 2));
        return Task.FromResult(distance);
    }
}

using OpenCvSharp;

namespace VisionEngine.AiInfer;

/// <summary>
/// YOLO 模型运行参数。
/// </summary>
public sealed record YoloInferOptions(
    string ModelPath,
    int InputWidth = 640,
    int InputHeight = 640,
    float ConfidenceThreshold = 0.25f,
    float NmsThreshold = 0.45f,
    IReadOnlyDictionary<int, string>? Labels = null,
    bool UseGpu = false,
    bool UseLetterBox = true);

/// <summary>
/// YOLO 输入缩放信息，用于把模型坐标还原到原图坐标。
/// </summary>
public sealed record YoloPreprocessInfo(
    int OriginalWidth,
    int OriginalHeight,
    int InputWidth,
    int InputHeight,
    float Scale,
    int PadLeft,
    int PadTop);

/// <summary>
/// 单个缺陷检测框。
/// </summary>
public sealed record YoloDetection(
    int ClassId,
    string ClassName,
    float Confidence,
    Rect BoundingBox);

/// <summary>
/// YOLO 推理结果，包含缺陷框、耗时和原图尺寸信息。
/// </summary>
public sealed record YoloResult(
    IReadOnlyList<YoloDetection> Detections,
    TimeSpan InferenceElapsed,
    TimeSpan TotalElapsed,
    int ImageWidth,
    int ImageHeight)
{
    public bool IsOk => Detections.Count == 0;
}

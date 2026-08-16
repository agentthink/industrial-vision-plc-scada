#if STANDARD_VERSION || HIGHEND_VERSION
using OpenCvSharp;
using VisionEngine.AiInfer;

namespace VisionEngine.Extend;

/// <summary>
/// 缺陷等级。
/// </summary>
public enum DefectGrade
{
    Ok,
    Minor,
    Major,
    Critical
}

/// <summary>
/// 像素到物理尺寸的标定参数。
/// </summary>
public sealed record PixelCalibration(double MillimeterPerPixelX, double MillimeterPerPixelY)
{
    public static PixelCalibration Square(double millimeterPerPixel)
        => new(millimeterPerPixel, millimeterPerPixel);
}

/// <summary>
/// 工件尺寸测量结果。
/// </summary>
public sealed record MeasurementResult(
    double WidthMillimeter,
    double HeightMillimeter,
    double AreaSquareMillimeter,
    Rect PixelRegion,
    bool IsQualified);

/// <summary>
/// 缺陷分级结果。
/// </summary>
public sealed record DefectGradeResult(
    DefectGrade Grade,
    string Reason,
    int DefectCount,
    float MaxConfidence,
    double MaxAreaSquareMillimeter);

/// <summary>
/// 尺寸测量和缺陷分级工具类。
/// </summary>
public static class MeasureHelper
{
    public static MeasurementResult MeasureByBoundingBox(
        Rect pixelRegion,
        PixelCalibration calibration,
        double minWidthMillimeter = 0,
        double maxWidthMillimeter = double.MaxValue,
        double minHeightMillimeter = 0,
        double maxHeightMillimeter = double.MaxValue)
    {
        ValidateCalibration(calibration);
        if (pixelRegion.Width <= 0 || pixelRegion.Height <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(pixelRegion), "测量区域宽高必须大于 0。");
        }

        var width = pixelRegion.Width * calibration.MillimeterPerPixelX;
        var height = pixelRegion.Height * calibration.MillimeterPerPixelY;
        var area = width * height;
        var qualified = width >= minWidthMillimeter
                     && width <= maxWidthMillimeter
                     && height >= minHeightMillimeter
                     && height <= maxHeightMillimeter;

        return new MeasurementResult(width, height, area, pixelRegion, qualified);
    }

    public static MeasurementResult MeasureLargestContour(
        Mat binaryOrGray,
        PixelCalibration calibration,
        double minWidthMillimeter = 0,
        double maxWidthMillimeter = double.MaxValue,
        double minHeightMillimeter = 0,
        double maxHeightMillimeter = double.MaxValue)
    {
        ValidateImage(binaryOrGray);
        using var gray = binaryOrGray.Channels() == 1 ? binaryOrGray.Clone() : ToGray(binaryOrGray);
        using var binary = new Mat();
        Cv2.Threshold(gray, binary, 0, 255, ThresholdTypes.Binary | ThresholdTypes.Otsu);
        Cv2.FindContours(binary, out var contours, out _, RetrievalModes.External, ContourApproximationModes.ApproxSimple);

        var largest = contours
            .Select(Cv2.BoundingRect)
            .OrderByDescending(rect => rect.Width * rect.Height)
            .FirstOrDefault();

        if (largest.Width <= 0 || largest.Height <= 0)
        {
            throw new InvalidOperationException("未找到可测量的工件轮廓。");
        }

        return MeasureByBoundingBox(largest, calibration, minWidthMillimeter, maxWidthMillimeter, minHeightMillimeter, maxHeightMillimeter);
    }

    public static DefectGradeResult GradeDefects(
        IReadOnlyList<YoloDetection> detections,
        PixelCalibration calibration,
        float minorConfidence = 0.30f,
        float majorConfidence = 0.60f,
        float criticalConfidence = 0.85f,
        double criticalAreaSquareMillimeter = 10)
    {
        ArgumentNullException.ThrowIfNull(detections);
        ValidateCalibration(calibration);

        if (detections.Count == 0)
        {
            return new DefectGradeResult(DefectGrade.Ok, "未检出缺陷。", 0, 0, 0);
        }

        var maxConfidence = detections.Max(x => x.Confidence);
        var maxArea = detections
            .Select(x => x.BoundingBox.Width * calibration.MillimeterPerPixelX * x.BoundingBox.Height * calibration.MillimeterPerPixelY)
            .DefaultIfEmpty(0)
            .Max();

        if (maxConfidence >= criticalConfidence || maxArea >= criticalAreaSquareMillimeter)
        {
            return new DefectGradeResult(DefectGrade.Critical, "高置信度或大面积缺陷，判定严重缺陷。", detections.Count, maxConfidence, maxArea);
        }

        if (maxConfidence >= majorConfidence)
        {
            return new DefectGradeResult(DefectGrade.Major, "中高置信度缺陷，判定主要缺陷。", detections.Count, maxConfidence, maxArea);
        }

        if (maxConfidence >= minorConfidence)
        {
            return new DefectGradeResult(DefectGrade.Minor, "低置信度缺陷，判定轻微缺陷。", detections.Count, maxConfidence, maxArea);
        }

        return new DefectGradeResult(DefectGrade.Ok, "缺陷置信度低于判定阈值。", detections.Count, maxConfidence, maxArea);
    }

    private static Mat ToGray(Mat source)
    {
        var gray = new Mat();
        Cv2.CvtColor(source, gray, ColorConversionCodes.BGR2GRAY);
        return gray;
    }

    private static void ValidateImage(Mat image)
    {
        ArgumentNullException.ThrowIfNull(image);
        if (image.Empty())
        {
            throw new ArgumentException("测量输入图像不能为空。", nameof(image));
        }
    }

    private static void ValidateCalibration(PixelCalibration calibration)
    {
        if (calibration.MillimeterPerPixelX <= 0 || calibration.MillimeterPerPixelY <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(calibration), "像素标定比例必须大于 0。");
        }
    }
}
#endif

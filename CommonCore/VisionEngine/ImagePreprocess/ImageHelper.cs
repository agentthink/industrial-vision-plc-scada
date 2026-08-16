using System.Drawing;
using System.Drawing.Imaging;
using OpenCvSharp;
using VisionEngine.CameraCommon;
using CvPoint = OpenCvSharp.Point;
using DrawingRectangle = System.Drawing.Rectangle;
using Size = OpenCvSharp.Size;

namespace VisionEngine.ImagePreprocess;

/// <summary>
/// 预处理流水线参数。未启用的步骤保持默认值即可。
/// </summary>
public sealed record ImagePreprocessOptions
{
    public bool ConvertToGray { get; init; }

    public bool EnableGaussianBlur { get; init; }

    public int GaussianKernelSize { get; init; } = 3;

    public double GaussianSigmaX { get; init; }

    public Rect? Roi { get; init; }

    public bool EnableThreshold { get; init; }

    public double Threshold { get; init; } = 128;

    public double MaxValue { get; init; } = 255;

    public ThresholdTypes ThresholdType { get; init; } = ThresholdTypes.Binary;

    public Size? ResizeTo { get; init; }

    public InterpolationFlags ResizeInterpolation { get; init; } = InterpolationFlags.Linear;
}

/// <summary>
/// 预处理统一返回结果。Success=false 时 ErrorMessage 写明失败原因。
/// </summary>
public sealed record ImagePreprocessResult(
    bool Success,
    Mat? Image,
    string ErrorMessage = "",
    Exception? Exception = null);

/// <summary>
/// 模板匹配结果。
/// </summary>
public sealed record TemplateMatchResult(
    double MinValue,
    double MaxValue,
    CvPoint MinLocation,
    CvPoint MaxLocation,
    Rect BestMatch,
    TemplateMatchModes Method);

/// <summary>
/// 图像预处理静态工具类，封装灰度、滤波、ROI、阈值、缩放、模板匹配和 Mat/Bitmap 互转。
/// </summary>
public static class ImageHelper
{
    public static Mat BitmapToMat(Bitmap bitmap)
    {
        ArgumentNullException.ThrowIfNull(bitmap);

        using var stream = new MemoryStream();
        bitmap.Save(stream, ImageFormat.Bmp);
        return Cv2.ImDecode(stream.ToArray(), ImreadModes.Color);
    }

    public static Bitmap MatToBitmap(Mat mat)
    {
        EnsureValidMat(mat, nameof(mat));

        var bytes = mat.ToBytes(".bmp");
        using var stream = new MemoryStream(bytes);
        using var bitmap = new Bitmap(stream);
        return new Bitmap(bitmap);
    }

    public static Mat CameraFrameToMat(CameraFrame frame, ImreadModes mode = ImreadModes.Color)
    {
        ArgumentNullException.ThrowIfNull(frame);
        if (frame.Data.Length == 0)
        {
            throw new ArgumentException("相机帧数据不能为空。", nameof(frame));
        }

        return Cv2.ImDecode(frame.Data, mode);
    }

    public static CameraFrame MatToCameraFrame(Mat mat, string cameraId, long sequence, string sourcePath = "")
    {
        EnsureValidMat(mat, nameof(mat));
        if (string.IsNullOrWhiteSpace(cameraId))
        {
            throw new ArgumentException("相机编号不能为空。", nameof(cameraId));
        }

        return new CameraFrame(
            cameraId,
            $"{cameraId}-PRE-{sequence:D8}",
            mat.ToBytes(".bmp"),
            mat.Width,
            mat.Height,
            DateTimeOffset.Now,
            sourcePath,
            sequence);
    }

    public static Mat ToGray(Mat source)
    {
        EnsureValidMat(source, nameof(source));
        if (source.Channels() == 1)
        {
            return source.Clone();
        }

        var output = new Mat();
        Cv2.CvtColor(source, output, ColorConversionCodes.BGR2GRAY);
        return output;
    }

    public static Bitmap ToGray(Bitmap source)
    {
        using var mat = BitmapToMat(source);
        using var gray = ToGray(mat);
        return MatToBitmap(gray);
    }

    public static Mat GaussianBlur(Mat source, int kernelSize = 3, double sigmaX = 0)
    {
        EnsureValidMat(source, nameof(source));
        EnsureOddKernel(kernelSize, nameof(kernelSize));

        var output = new Mat();
        Cv2.GaussianBlur(source, output, new Size(kernelSize, kernelSize), sigmaX);
        return output;
    }

    public static Bitmap GaussianBlur(Bitmap source, int kernelSize = 3, double sigmaX = 0)
    {
        using var mat = BitmapToMat(source);
        using var blurred = GaussianBlur(mat, kernelSize, sigmaX);
        return MatToBitmap(blurred);
    }

    public static Mat CropRoi(Mat source, Rect roi)
    {
        EnsureValidMat(source, nameof(source));
        EnsureRoi(source, roi);
        return new Mat(source, roi).Clone();
    }

    public static Bitmap CropRoi(Bitmap source, DrawingRectangle roi)
    {
        using var mat = BitmapToMat(source);
        using var cropped = CropRoi(mat, new Rect(roi.X, roi.Y, roi.Width, roi.Height));
        return MatToBitmap(cropped);
    }

    public static Mat ThresholdBinary(Mat source, double threshold = 128, double maxValue = 255, ThresholdTypes type = ThresholdTypes.Binary)
    {
        EnsureValidMat(source, nameof(source));

        using var gray = source.Channels() == 1 ? source.Clone() : ToGray(source);
        var output = new Mat();
        Cv2.Threshold(gray, output, threshold, maxValue, type);
        return output;
    }

    public static Bitmap ThresholdBinary(Bitmap source, double threshold = 128, double maxValue = 255, ThresholdTypes type = ThresholdTypes.Binary)
    {
        using var mat = BitmapToMat(source);
        using var binary = ThresholdBinary(mat, threshold, maxValue, type);
        return MatToBitmap(binary);
    }

    public static Mat Resize(Mat source, int width, int height, InterpolationFlags interpolation = InterpolationFlags.Linear)
    {
        EnsureValidMat(source, nameof(source));
        if (width <= 0 || height <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(width), "图像缩放宽高必须大于 0。");
        }

        var output = new Mat();
        Cv2.Resize(source, output, new Size(width, height), 0, 0, interpolation);
        return output;
    }

    public static Bitmap Resize(Bitmap source, int width, int height, InterpolationFlags interpolation = InterpolationFlags.Linear)
    {
        using var mat = BitmapToMat(source);
        using var resized = Resize(mat, width, height, interpolation);
        return MatToBitmap(resized);
    }

    public static TemplateMatchResult MatchTemplate(
        Mat source,
        Mat template,
        TemplateMatchModes method = TemplateMatchModes.CCoeffNormed)
    {
        EnsureValidMat(source, nameof(source));
        EnsureValidMat(template, nameof(template));
        if (template.Width > source.Width || template.Height > source.Height)
        {
            throw new ArgumentException("模板图像尺寸不能大于原图。", nameof(template));
        }

        using var result = new Mat();
        Cv2.MatchTemplate(source, template, result, method);
        Cv2.MinMaxLoc(result, out var minValue, out var maxValue, out var minLocation, out var maxLocation);

        var bestLocation = method is TemplateMatchModes.SqDiff or TemplateMatchModes.SqDiffNormed
            ? minLocation
            : maxLocation;

        return new TemplateMatchResult(
            minValue,
            maxValue,
            minLocation,
            maxLocation,
            new Rect(bestLocation.X, bestLocation.Y, template.Width, template.Height),
            method);
    }

    public static TemplateMatchResult MatchTemplate(
        Bitmap source,
        Bitmap template,
        TemplateMatchModes method = TemplateMatchModes.CCoeffNormed)
    {
        using var sourceMat = BitmapToMat(source);
        using var templateMat = BitmapToMat(template);
        return MatchTemplate(sourceMat, templateMat, method);
    }

    public static ImagePreprocessResult Process(Mat source, ImagePreprocessOptions options)
    {
        try
        {
            EnsureValidMat(source, nameof(source));
            ArgumentNullException.ThrowIfNull(options);

            Mat current = source.Clone();
            try
            {
                if (options.Roi is { } roi)
                {
                    var next = CropRoi(current, roi);
                    current.Dispose();
                    current = next;
                }

                if (options.ConvertToGray)
                {
                    var next = ToGray(current);
                    current.Dispose();
                    current = next;
                }

                if (options.EnableGaussianBlur)
                {
                    var next = GaussianBlur(current, options.GaussianKernelSize, options.GaussianSigmaX);
                    current.Dispose();
                    current = next;
                }

                if (options.EnableThreshold)
                {
                    var next = ThresholdBinary(current, options.Threshold, options.MaxValue, options.ThresholdType);
                    current.Dispose();
                    current = next;
                }

                if (options.ResizeTo is { } size)
                {
                    var next = Resize(current, size.Width, size.Height, options.ResizeInterpolation);
                    current.Dispose();
                    current = next;
                }

                return new ImagePreprocessResult(true, current);
            }
            catch
            {
                current.Dispose();
                throw;
            }
        }
        catch (Exception ex)
        {
            return new ImagePreprocessResult(false, null, ex.Message, ex);
        }
    }

    public static ImagePreprocessResult Process(Bitmap source, ImagePreprocessOptions options)
    {
        try
        {
            using var mat = BitmapToMat(source);
            return Process(mat, options);
        }
        catch (Exception ex)
        {
            return new ImagePreprocessResult(false, null, ex.Message, ex);
        }
    }

    public static ImagePreprocessResult Process(CameraFrame frame, ImagePreprocessOptions options)
    {
        try
        {
            using var mat = CameraFrameToMat(frame);
            return Process(mat, options);
        }
        catch (Exception ex)
        {
            return new ImagePreprocessResult(false, null, ex.Message, ex);
        }
    }

    public static CameraFrame ProcessToCameraFrame(CameraFrame frame, ImagePreprocessOptions options)
    {
        using var processed = Process(frame, options).Image
            ?? throw new InvalidOperationException("相机帧预处理失败，无法输出 CameraFrame。");

        return MatToCameraFrame(processed, frame.CameraId, frame.Sequence, frame.SourcePath);
    }

    private static void EnsureValidMat(Mat mat, string parameterName)
    {
        ArgumentNullException.ThrowIfNull(mat, parameterName);
        if (mat.Empty())
        {
            throw new ArgumentException("图像 Mat 不能为空。", parameterName);
        }
    }

    private static void EnsureOddKernel(int kernelSize, string parameterName)
    {
        if (kernelSize <= 0 || kernelSize % 2 == 0)
        {
            throw new ArgumentOutOfRangeException(parameterName, "高斯滤波核大小必须为大于 0 的奇数。");
        }
    }

    private static void EnsureRoi(Mat source, Rect roi)
    {
        if (roi.Width <= 0 || roi.Height <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(roi), "ROI 宽高必须大于 0。");
        }

        if (roi.X < 0 || roi.Y < 0 || roi.Right > source.Width || roi.Bottom > source.Height)
        {
            throw new ArgumentOutOfRangeException(nameof(roi), "ROI 超出原图范围。");
        }
    }
}

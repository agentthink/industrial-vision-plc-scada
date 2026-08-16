#if STANDARD_VERSION || HIGHEND_VERSION
using OpenCvSharp;
using VisionEngine.CameraCommon;

namespace VisionEngine.Extend;

/// <summary>
/// OCR 识别参数。当前实现提供轻量级字符区域分割与可替换字典，后续可接入工业 OCR 引擎。
/// </summary>
public sealed record OcrOptions(
    Rect? Roi = null,
    double Threshold = 128,
    int MinCharacterWidth = 3,
    int MinCharacterHeight = 8,
    IReadOnlyDictionary<int, string>? CharacterDictionary = null);

/// <summary>
/// 单个 OCR 字符区域。
/// </summary>
public sealed record OcrCharacterBox(string Text, Rect BoundingBox, float Confidence);

/// <summary>
/// OCR 识别结果。
/// </summary>
public sealed record OcrResult(string Text, IReadOnlyList<OcrCharacterBox> Characters, TimeSpan Elapsed);

/// <summary>
/// OCR 帮助类，用于标准版和高端版字符识别预处理与结果封装。
/// </summary>
public static class OcrHelper
{
    public static OcrResult Recognize(Mat source, OcrOptions? options = null)
    {
        var started = DateTimeOffset.Now;
        options ??= new OcrOptions();
        EnsureValidImage(source, nameof(source));

        using var roiImage = options.Roi is { } roi ? Crop(source, roi) : source.Clone();
        using var gray = ToGray(roiImage);
        using var binary = new Mat();
        Cv2.Threshold(gray, binary, options.Threshold, 255, ThresholdTypes.BinaryInv);

        Cv2.FindContours(binary, out var contours, out _, RetrievalModes.External, ContourApproximationModes.ApproxSimple);

        var boxes = contours
            .Select(Cv2.BoundingRect)
            .Where(rect => rect.Width >= options.MinCharacterWidth && rect.Height >= options.MinCharacterHeight)
            .OrderBy(rect => rect.X)
            .Select((rect, index) =>
            {
                var text = options.CharacterDictionary is not null && options.CharacterDictionary.TryGetValue(index, out var value)
                    ? value
                    : "?";

                var offsetRect = options.Roi is { } roi
                    ? new Rect(rect.X + roi.X, rect.Y + roi.Y, rect.Width, rect.Height)
                    : rect;

                return new OcrCharacterBox(text, offsetRect, 0.60f);
            })
            .ToArray();

        var text = string.Concat(boxes.Select(x => x.Text));
        return new OcrResult(text, boxes, DateTimeOffset.Now - started);
    }

    public static OcrResult Recognize(CameraFrame frame, OcrOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(frame);
        using var source = Cv2.ImDecode(frame.Data, ImreadModes.Color);
        return Recognize(source, options);
    }

    public static Mat DrawOcrResult(Mat source, OcrResult result)
    {
        EnsureValidImage(source, nameof(source));
        ArgumentNullException.ThrowIfNull(result);

        var output = source.Clone();
        foreach (var character in result.Characters)
        {
            Cv2.Rectangle(output, character.BoundingBox, Scalar.DeepSkyBlue, 2);
            Cv2.PutText(
                output,
                character.Text,
                new Point(character.BoundingBox.X, Math.Max(15, character.BoundingBox.Y - 4)),
                HersheyFonts.HersheySimplex,
                0.6,
                Scalar.Yellow,
                2);
        }

        return output;
    }

    private static Mat Crop(Mat source, Rect roi)
    {
        if (roi.Width <= 0 || roi.Height <= 0 || roi.X < 0 || roi.Y < 0 || roi.Right > source.Width || roi.Bottom > source.Height)
        {
            throw new ArgumentOutOfRangeException(nameof(roi), "OCR ROI 超出图像范围。");
        }

        return new Mat(source, roi).Clone();
    }

    private static Mat ToGray(Mat source)
    {
        if (source.Channels() == 1)
        {
            return source.Clone();
        }

        var gray = new Mat();
        Cv2.CvtColor(source, gray, ColorConversionCodes.BGR2GRAY);
        return gray;
    }

    private static void EnsureValidImage(Mat image, string parameterName)
    {
        ArgumentNullException.ThrowIfNull(image, parameterName);
        if (image.Empty())
        {
            throw new ArgumentException("OCR 输入图像不能为空。", parameterName);
        }
    }
}
#endif

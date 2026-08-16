using System.Diagnostics;
using Microsoft.ML.OnnxRuntime;
using Microsoft.ML.OnnxRuntime.Tensors;
using OpenCvSharp;
using VisionEngine.CameraCommon;

namespace VisionEngine.AiInfer;

/// <summary>
/// 基于 ONNX Runtime 的 YOLO 推理封装，负责输入预处理、推理执行、结果解码和标注绘图。
/// </summary>
public sealed class OnnxRuntimeInfer : IDisposable
{
    private readonly YoloInferOptions _options;
    private readonly InferenceSession _session;
    private readonly string _inputName;
    private bool _disposed;

    public OnnxRuntimeInfer(YoloInferOptions options)
    {
        _options = ValidateOptions(options);
        _session = CreateSession(_options);
        _inputName = _session.InputMetadata.Keys.FirstOrDefault()
            ?? throw new InvalidOperationException("ONNX 模型没有输入节点。");
    }

    public YoloResult Infer(Mat source)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        EnsureValidImage(source, nameof(source));

        var totalWatch = Stopwatch.StartNew();
        using var inputImage = PreprocessToMat(source, out var preprocessInfo);
        var inputTensor = CreateInputTensor(inputImage);
        var input = NamedOnnxValue.CreateFromTensor(_inputName, inputTensor);

        var inferenceWatch = Stopwatch.StartNew();
        using var outputs = _session.Run([input]);
        inferenceWatch.Stop();

        var outputTensor = outputs.First().AsTensor<float>();
        var detections = Decode(outputTensor, preprocessInfo, _options);
        var filtered = ApplyNms(detections, _options.NmsThreshold);
        totalWatch.Stop();

        return new YoloResult(
            filtered,
            inferenceWatch.Elapsed,
            totalWatch.Elapsed,
            source.Width,
            source.Height);
    }

    public YoloResult Infer(CameraFrame frame)
    {
        ArgumentNullException.ThrowIfNull(frame);
        if (frame.Data.Length == 0)
        {
            throw new ArgumentException("相机帧数据不能为空。", nameof(frame));
        }

        using var source = Cv2.ImDecode(frame.Data, ImreadModes.Color);
        return Infer(source);
    }

    public async Task<YoloResult> InferAsync(Mat source, CancellationToken cancellationToken = default)
    {
        return await Task.Run(() =>
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Infer(source);
        }, cancellationToken);
    }

    public async Task<YoloResult> InferAsync(CameraFrame frame, CancellationToken cancellationToken = default)
    {
        return await Task.Run(() =>
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Infer(frame);
        }, cancellationToken);
    }

    public Mat DrawDetections(Mat source, YoloResult result, Scalar? boxColor = null, Scalar? textColor = null)
    {
        EnsureValidImage(source, nameof(source));
        ArgumentNullException.ThrowIfNull(result);

        var output = source.Clone();
        var rectangleColor = boxColor ?? Scalar.Red;
        var labelColor = textColor ?? Scalar.Yellow;

        foreach (var detection in result.Detections)
        {
            Cv2.Rectangle(output, detection.BoundingBox, rectangleColor, 2);

            var label = $"{detection.ClassName} {detection.Confidence:P1}";
            var textOrigin = new Point(detection.BoundingBox.X, Math.Max(15, detection.BoundingBox.Y - 5));
            Cv2.PutText(
                output,
                label,
                textOrigin,
                HersheyFonts.HersheySimplex,
                0.6,
                labelColor,
                2);
        }

        return output;
    }

    public CameraFrame DrawDetections(CameraFrame frame, YoloResult result)
    {
        ArgumentNullException.ThrowIfNull(frame);
        using var source = Cv2.ImDecode(frame.Data, ImreadModes.Color);
        using var annotated = DrawDetections(source, result);

        return frame with
        {
            Data = annotated.ToBytes(".bmp"),
            Width = annotated.Width,
            Height = annotated.Height,
            Timestamp = DateTimeOffset.Now
        };
    }

    public YoloResult InferAndDraw(Mat source, out Mat annotated)
    {
        var result = Infer(source);
        annotated = DrawDetections(source, result);
        return result;
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _session.Dispose();
        _disposed = true;
    }

    private static YoloInferOptions ValidateOptions(YoloInferOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        if (string.IsNullOrWhiteSpace(options.ModelPath))
        {
            throw new ArgumentException("ONNX 模型路径不能为空。", nameof(options));
        }

        if (!File.Exists(options.ModelPath))
        {
            throw new FileNotFoundException("ONNX 模型文件不存在。", options.ModelPath);
        }

        if (options.InputWidth <= 0 || options.InputHeight <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(options), "模型输入宽高必须大于 0。");
        }

        if (options.ConfidenceThreshold is < 0 or > 1)
        {
            throw new ArgumentOutOfRangeException(nameof(options), "置信度阈值必须位于 0 到 1 之间。");
        }

        if (options.NmsThreshold is < 0 or > 1)
        {
            throw new ArgumentOutOfRangeException(nameof(options), "NMS 阈值必须位于 0 到 1 之间。");
        }

        return options;
    }

    private static InferenceSession CreateSession(YoloInferOptions options)
    {
        var sessionOptions = new SessionOptions();
        if (options.UseGpu)
        {
            try
            {
                sessionOptions.AppendExecutionProvider_CUDA();
            }
            catch (Exception ex)
            {
                sessionOptions.Dispose();
                throw new InvalidOperationException("启用 ONNX Runtime GPU 失败，请确认 CUDA/cuDNN 与显卡驱动已正确安装。", ex);
            }
        }

        return new InferenceSession(options.ModelPath, sessionOptions);
    }

    private Mat PreprocessToMat(Mat source, out YoloPreprocessInfo preprocessInfo)
    {
        if (!_options.UseLetterBox)
        {
            var resizedDirect = new Mat();
            Cv2.Resize(source, resizedDirect, new Size(_options.InputWidth, _options.InputHeight));
            preprocessInfo = new YoloPreprocessInfo(
                source.Width,
                source.Height,
                _options.InputWidth,
                _options.InputHeight,
                Math.Min((float)_options.InputWidth / source.Width, (float)_options.InputHeight / source.Height),
                0,
                0);
            return resizedDirect;
        }

        var scale = Math.Min((float)_options.InputWidth / source.Width, (float)_options.InputHeight / source.Height);
        var resizedWidth = Math.Max(1, (int)Math.Round(source.Width * scale));
        var resizedHeight = Math.Max(1, (int)Math.Round(source.Height * scale));
        var padLeft = (_options.InputWidth - resizedWidth) / 2;
        var padTop = (_options.InputHeight - resizedHeight) / 2;

        using var resized = new Mat();
        Cv2.Resize(source, resized, new Size(resizedWidth, resizedHeight));

        var output = new Mat(new Size(_options.InputWidth, _options.InputHeight), MatType.CV_8UC3, new Scalar(114, 114, 114));
        var roi = new Rect(padLeft, padTop, resizedWidth, resizedHeight);
        resized.CopyTo(new Mat(output, roi));

        preprocessInfo = new YoloPreprocessInfo(
            source.Width,
            source.Height,
            _options.InputWidth,
            _options.InputHeight,
            scale,
            padLeft,
            padTop);

        return output;
    }

    private static DenseTensor<float> CreateInputTensor(Mat inputImage)
    {
        using var rgb = new Mat();
        Cv2.CvtColor(inputImage, rgb, ColorConversionCodes.BGR2RGB);

        var tensor = new DenseTensor<float>([1, 3, inputImage.Height, inputImage.Width]);
        for (var y = 0; y < inputImage.Height; y++)
        {
            for (var x = 0; x < inputImage.Width; x++)
            {
                var pixel = rgb.At<Vec3b>(y, x);
                tensor[0, 0, y, x] = pixel.Item0 / 255f;
                tensor[0, 1, y, x] = pixel.Item1 / 255f;
                tensor[0, 2, y, x] = pixel.Item2 / 255f;
            }
        }

        return tensor;
    }

    private static IReadOnlyList<YoloDetection> Decode(Tensor<float> output, YoloPreprocessInfo info, YoloInferOptions options)
    {
        var dims = output.Dimensions.ToArray();
        return dims.Length switch
        {
            3 when dims[1] <= dims[2] => DecodeChannelFirst(output, dims[1], dims[2], info, options),
            3 => DecodeRowFirst(output, dims[1], dims[2], info, options),
            2 => DecodeTwoDimensional(output, dims[0], dims[1], info, options),
            _ => throw new NotSupportedException($"不支持的 YOLO 输出维度：{string.Join("x", dims)}")
        };
    }

    private static IReadOnlyList<YoloDetection> DecodeChannelFirst(
        Tensor<float> output,
        int attributeCount,
        int candidateCount,
        YoloPreprocessInfo info,
        YoloInferOptions options)
    {
        var detections = new List<YoloDetection>();
        for (var i = 0; i < candidateCount; i++)
        {
            var row = new float[attributeCount];
            for (var attr = 0; attr < attributeCount; attr++)
            {
                row[attr] = output[0, attr, i];
            }

            TryAddDetection(row, info, options, detections);
        }

        return detections;
    }

    private static IReadOnlyList<YoloDetection> DecodeRowFirst(
        Tensor<float> output,
        int candidateCount,
        int attributeCount,
        YoloPreprocessInfo info,
        YoloInferOptions options)
    {
        var detections = new List<YoloDetection>();
        for (var i = 0; i < candidateCount; i++)
        {
            var row = new float[attributeCount];
            for (var attr = 0; attr < attributeCount; attr++)
            {
                row[attr] = output[0, i, attr];
            }

            TryAddDetection(row, info, options, detections);
        }

        return detections;
    }

    private static IReadOnlyList<YoloDetection> DecodeTwoDimensional(
        Tensor<float> output,
        int candidateCount,
        int attributeCount,
        YoloPreprocessInfo info,
        YoloInferOptions options)
    {
        var detections = new List<YoloDetection>();
        for (var i = 0; i < candidateCount; i++)
        {
            var row = new float[attributeCount];
            for (var attr = 0; attr < attributeCount; attr++)
            {
                row[attr] = output[i, attr];
            }

            TryAddDetection(row, info, options, detections);
        }

        return detections;
    }

    private static void TryAddDetection(
        IReadOnlyList<float> row,
        YoloPreprocessInfo info,
        YoloInferOptions options,
        ICollection<YoloDetection> detections)
    {
        if (row.Count < 6)
        {
            return;
        }

        var objectness = row.Count > 6 ? Clamp01(row[4]) : 1f;
        var classStart = row.Count > 6 ? 5 : 4;
        var bestClass = -1;
        var bestClassScore = 0f;

        for (var i = classStart; i < row.Count; i++)
        {
            var score = Clamp01(row[i]);
            if (score > bestClassScore)
            {
                bestClassScore = score;
                bestClass = i - classStart;
            }
        }

        var confidence = objectness * bestClassScore;
        if (confidence < options.ConfidenceThreshold || bestClass < 0)
        {
            return;
        }

        var box = RestoreBox(row[0], row[1], row[2], row[3], info);
        if (box.Width <= 0 || box.Height <= 0)
        {
            return;
        }

        var className = options.Labels is not null && options.Labels.TryGetValue(bestClass, out var label)
            ? label
            : $"Class{bestClass}";

        detections.Add(new YoloDetection(bestClass, className, confidence, box));
    }

    private static Rect RestoreBox(float centerX, float centerY, float width, float height, YoloPreprocessInfo info)
    {
        var x1 = (centerX - width / 2f - info.PadLeft) / info.Scale;
        var y1 = (centerY - height / 2f - info.PadTop) / info.Scale;
        var x2 = (centerX + width / 2f - info.PadLeft) / info.Scale;
        var y2 = (centerY + height / 2f - info.PadTop) / info.Scale;

        var left = ClampToInt(x1, 0, info.OriginalWidth - 1);
        var top = ClampToInt(y1, 0, info.OriginalHeight - 1);
        var right = ClampToInt(x2, 0, info.OriginalWidth - 1);
        var bottom = ClampToInt(y2, 0, info.OriginalHeight - 1);

        return new Rect(left, top, Math.Max(0, right - left), Math.Max(0, bottom - top));
    }

    private static IReadOnlyList<YoloDetection> ApplyNms(IReadOnlyList<YoloDetection> detections, float threshold)
    {
        var result = new List<YoloDetection>();
        var candidates = detections
            .OrderByDescending(x => x.Confidence)
            .ToList();

        while (candidates.Count > 0)
        {
            var best = candidates[0];
            result.Add(best);
            candidates.RemoveAt(0);
            candidates.RemoveAll(candidate =>
                candidate.ClassId == best.ClassId &&
                CalculateIoU(best.BoundingBox, candidate.BoundingBox) > threshold);
        }

        return result;
    }

    private static float CalculateIoU(Rect a, Rect b)
    {
        var intersectionLeft = Math.Max(a.Left, b.Left);
        var intersectionTop = Math.Max(a.Top, b.Top);
        var intersectionRight = Math.Min(a.Right, b.Right);
        var intersectionBottom = Math.Min(a.Bottom, b.Bottom);
        var intersectionWidth = Math.Max(0, intersectionRight - intersectionLeft);
        var intersectionHeight = Math.Max(0, intersectionBottom - intersectionTop);
        var intersectionArea = intersectionWidth * intersectionHeight;
        var unionArea = a.Width * a.Height + b.Width * b.Height - intersectionArea;

        return unionArea <= 0 ? 0 : (float)intersectionArea / unionArea;
    }

    private static float Clamp01(float value)
        => Math.Clamp(value, 0f, 1f);

    private static int ClampToInt(float value, int min, int max)
        => Math.Clamp((int)Math.Round(value), min, max);

    private static void EnsureValidImage(Mat image, string parameterName)
    {
        ArgumentNullException.ThrowIfNull(image, parameterName);
        if (image.Empty())
        {
            throw new ArgumentException("输入图像不能为空。", parameterName);
        }
    }
}

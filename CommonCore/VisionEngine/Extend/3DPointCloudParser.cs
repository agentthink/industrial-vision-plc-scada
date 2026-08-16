#if HIGHEND_VERSION
using OpenCvSharp;

namespace VisionEngine.Extend;

/// <summary>
/// 3D 点云单点。
/// </summary>
public readonly record struct PointCloudPoint(float X, float Y, float Z, byte Intensity = 0);

/// <summary>
/// 点云解析结果。
/// </summary>
public sealed record PointCloudFrame(
    string FrameId,
    IReadOnlyList<PointCloudPoint> Points,
    DateTimeOffset Timestamp,
    int Width,
    int Height);

/// <summary>
/// 深度图解析参数。
/// </summary>
public sealed record PointCloudParseOptions(
    float ScaleX = 1,
    float ScaleY = 1,
    float ScaleZ = 1,
    float InvalidDepth = 0);

/// <summary>
/// 3D 深度图点云解析预留接口。
/// </summary>
public interface IPointCloudParser
{
    PointCloudFrame ParseDepthMap(Mat depthMap, string frameId, PointCloudParseOptions? options = null);

    PointCloudFrame ParseXyzText(string filePath, string frameId);
}

/// <summary>
/// 3D 点云解析器。当前支持深度图和 XYZ 文本点云，后续可接入 3D 相机厂商 SDK。
/// </summary>
public sealed class ThreeDPointCloudParser : IPointCloudParser
{
    public PointCloudFrame ParseDepthMap(Mat depthMap, string frameId, PointCloudParseOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(depthMap);
        if (depthMap.Empty())
        {
            throw new ArgumentException("深度图不能为空。", nameof(depthMap));
        }

        if (string.IsNullOrWhiteSpace(frameId))
        {
            throw new ArgumentException("点云帧编号不能为空。", nameof(frameId));
        }

        options ??= new PointCloudParseOptions();
        var points = new List<PointCloudPoint>(depthMap.Width * depthMap.Height);

        for (var y = 0; y < depthMap.Height; y++)
        {
            for (var x = 0; x < depthMap.Width; x++)
            {
                var depth = ReadDepth(depthMap, y, x);
                if (Math.Abs(depth - options.InvalidDepth) < float.Epsilon)
                {
                    continue;
                }

                points.Add(new PointCloudPoint(
                    x * options.ScaleX,
                    y * options.ScaleY,
                    depth * options.ScaleZ));
            }
        }

        return new PointCloudFrame(frameId, points, DateTimeOffset.Now, depthMap.Width, depthMap.Height);
    }

    public PointCloudFrame ParseXyzText(string filePath, string frameId)
    {
        if (!File.Exists(filePath))
        {
            throw new FileNotFoundException("XYZ 点云文件不存在。", filePath);
        }

        var points = new List<PointCloudPoint>();
        foreach (var line in File.ReadLines(filePath))
        {
            if (string.IsNullOrWhiteSpace(line))
            {
                continue;
            }

            var parts = line.Split([' ', ',', '\t'], StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length < 3)
            {
                continue;
            }

            if (float.TryParse(parts[0], out var x)
                && float.TryParse(parts[1], out var y)
                && float.TryParse(parts[2], out var z))
            {
                points.Add(new PointCloudPoint(x, y, z));
            }
        }

        return new PointCloudFrame(frameId, points, DateTimeOffset.Now, 0, 0);
    }

    private static float ReadDepth(Mat depthMap, int row, int column)
    {
        return depthMap.Depth() switch
        {
            MatType.CV_8U => depthMap.At<byte>(row, column),
            MatType.CV_16U => depthMap.At<ushort>(row, column),
            MatType.CV_16S => depthMap.At<short>(row, column),
            MatType.CV_32S => depthMap.At<int>(row, column),
            MatType.CV_32F => depthMap.At<float>(row, column),
            MatType.CV_64F => (float)depthMap.At<double>(row, column),
            _ => throw new NotSupportedException($"不支持的深度图类型：{depthMap.Type()}")
        };
    }
}
#endif

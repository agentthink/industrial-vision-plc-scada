using SixLabors.ImageSharp;
using VisionEngine.CameraCommon;

namespace VisionEngine.VirtualCamera;

/// <summary>
/// 从 SimResource 图集目录顺序读取图片，读到末尾后自动回到第一张。
/// </summary>
public sealed class ImageCycleReader
{
    private static readonly HashSet<string> SupportedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".bmp",
        ".jpg",
        ".jpeg",
        ".png",
        ".tif",
        ".tiff"
    };

    private readonly object _syncRoot = new();
    private readonly List<string> _imageFiles = [];
    private int _currentIndex;

    public ImageCycleReader(string imageDirectory)
    {
        ImageDirectory = string.IsNullOrWhiteSpace(imageDirectory)
            ? throw new ArgumentException("图集目录不能为空。", nameof(imageDirectory))
            : imageDirectory;

        Reload();
    }

    public string ImageDirectory { get; }

    public int Count
    {
        get
        {
            lock (_syncRoot)
            {
                return _imageFiles.Count;
            }
        }
    }

    public void Reload()
    {
        if (!Directory.Exists(ImageDirectory))
        {
            Directory.CreateDirectory(ImageDirectory);
        }

        var files = Directory.EnumerateFiles(ImageDirectory, "*.*", SearchOption.AllDirectories)
            .Where(path => SupportedExtensions.Contains(Path.GetExtension(path)))
            .OrderBy(path => path, StringComparer.OrdinalIgnoreCase)
            .ToList();

        lock (_syncRoot)
        {
            _imageFiles.Clear();
            _imageFiles.AddRange(files);
            _currentIndex = 0;
        }
    }

    public void Reset()
    {
        lock (_syncRoot)
        {
            _currentIndex = 0;
        }
    }

    public CameraFrame ReadNext(string cameraId, long sequence)
    {
        string imagePath;

        lock (_syncRoot)
        {
            if (_imageFiles.Count == 0)
            {
                throw new InvalidOperationException($"虚拟相机图集目录没有可读取图片：{ImageDirectory}");
            }

            imagePath = _imageFiles[_currentIndex];
            _currentIndex = (_currentIndex + 1) % _imageFiles.Count;
        }

        var bytes = File.ReadAllBytes(imagePath);
        var info = Image.Identify(imagePath);
        var width = info?.Width ?? 0;
        var height = info?.Height ?? 0;
        var frameId = $"{cameraId}-{sequence:D8}";

        return new CameraFrame(
            cameraId,
            frameId,
            bytes,
            width,
            height,
            DateTimeOffset.Now,
            imagePath,
            sequence);
    }
}

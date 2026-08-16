using System.Security.Cryptography;
using VisionEngine.AiInfer;

namespace VisionEngine.ModelManager;

/// <summary>
/// 模型加载来源。
/// </summary>
public enum ModelLoadSource
{
    Primary,
    Backup
}

/// <summary>
/// 模型热加载配置。
/// </summary>
public sealed record ModelHotLoaderOptions(
    string ModelPath,
    string BackupModelDirectory,
    string? ExpectedMd5 = null,
    TimeSpan? WatchDebounceInterval = null,
    int InputWidth = 640,
    int InputHeight = 640,
    float ConfidenceThreshold = 0.25f,
    float NmsThreshold = 0.45f,
    IReadOnlyDictionary<int, string>? Labels = null,
    bool UseGpu = false,
    bool UseLetterBox = true);

/// <summary>
/// 模型加载结果。
/// </summary>
public sealed record ModelLoadResult(
    bool Success,
    string ModelPath,
    ModelLoadSource Source,
    string Md5,
    DateTimeOffset LoadedAt,
    string Message,
    Exception? Exception = null);

/// <summary>
/// 模型热加载事件参数。
/// </summary>
public sealed class ModelReloadedEventArgs : EventArgs
{
    public ModelReloadedEventArgs(ModelLoadResult result)
    {
        Result = result;
    }

    public ModelLoadResult Result { get; }
}

/// <summary>
/// ONNX 模型热加载器。监听模型文件变更，动态释放旧推理 Session 并创建新 Runtime 会话。
/// 主模型损坏或 MD5 不匹配时，自动降级加载 BackupModel 目录中的备用模型。
/// </summary>
public sealed class ModelHotLoader : IDisposable
{
    private readonly ModelHotLoaderOptions _options;
    private readonly object _syncRoot = new();
    private readonly Timer _reloadTimer;
    private FileSystemWatcher? _watcher;
    private OnnxRuntimeInfer? _runtime;
    private bool _disposed;

    public ModelHotLoader(ModelHotLoaderOptions options)
    {
        _options = ValidateOptions(options);
        _reloadTimer = new Timer(_ => ReloadFromWatcher(), null, Timeout.InfiniteTimeSpan, Timeout.InfiniteTimeSpan);
    }

    public event EventHandler<ModelReloadedEventArgs>? ModelReloaded;

    public event EventHandler<ModelReloadedEventArgs>? ModelLoadFailed;

    public ModelLoadResult? LastLoadResult { get; private set; }

    public bool IsLoaded
    {
        get
        {
            lock (_syncRoot)
            {
                return _runtime is not null;
            }
        }
    }

    public void Start()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        Reload();
        StartWatcher();
    }

    public ModelLoadResult Reload()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        var result = TryLoadPrimary();
        if (!result.Success)
        {
            result = TryLoadBackup(result.Exception ?? new InvalidOperationException(result.Message));
        }

        LastLoadResult = result;
        RaiseResult(result);
        return result;
    }

    public YoloResult Infer(OpenCvSharp.Mat source)
    {
        var runtime = GetRuntime();
        return runtime.Infer(source);
    }

    public YoloResult Infer(CameraCommon.CameraFrame frame)
    {
        var runtime = GetRuntime();
        return runtime.Infer(frame);
    }

    public Task<YoloResult> InferAsync(OpenCvSharp.Mat source, CancellationToken cancellationToken = default)
    {
        var runtime = GetRuntime();
        return runtime.InferAsync(source, cancellationToken);
    }

    public Task<YoloResult> InferAsync(CameraCommon.CameraFrame frame, CancellationToken cancellationToken = default)
    {
        var runtime = GetRuntime();
        return runtime.InferAsync(frame, cancellationToken);
    }

    public static string ComputeMd5(string filePath)
    {
        if (!File.Exists(filePath))
        {
            throw new FileNotFoundException("模型文件不存在，无法计算 MD5。", filePath);
        }

        using var md5 = MD5.Create();
        using var stream = File.Open(filePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        var hash = md5.ComputeHash(stream);
        return Convert.ToHexString(hash).ToLowerInvariant();
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _reloadTimer.Dispose();
        _watcher?.Dispose();

        lock (_syncRoot)
        {
            _runtime?.Dispose();
            _runtime = null;
        }
    }

    private ModelLoadResult TryLoadPrimary()
    {
        try
        {
            ValidateModelFile(_options.ModelPath, _options.ExpectedMd5);
            var md5 = ComputeMd5(_options.ModelPath);
            ReplaceRuntime(_options.ModelPath);

            return new ModelLoadResult(
                true,
                _options.ModelPath,
                ModelLoadSource.Primary,
                md5,
                DateTimeOffset.Now,
                "主模型加载成功。");
        }
        catch (Exception ex)
        {
            return new ModelLoadResult(
                false,
                _options.ModelPath,
                ModelLoadSource.Primary,
                "",
                DateTimeOffset.Now,
                $"主模型加载失败：{ex.Message}",
                ex);
        }
    }

    private ModelLoadResult TryLoadBackup(Exception primaryException)
    {
        try
        {
            var backupModel = FindBackupModel();
            ValidateModelFile(backupModel, expectedMd5: null);
            var md5 = ComputeMd5(backupModel);
            ReplaceRuntime(backupModel);

            return new ModelLoadResult(
                true,
                backupModel,
                ModelLoadSource.Backup,
                md5,
                DateTimeOffset.Now,
                $"主模型不可用，已自动降级加载备用模型。主模型异常：{primaryException.Message}");
        }
        catch (Exception backupException)
        {
            return new ModelLoadResult(
                false,
                _options.BackupModelDirectory,
                ModelLoadSource.Backup,
                "",
                DateTimeOffset.Now,
                $"主模型和备用模型均加载失败。主模型异常：{primaryException.Message}；备用模型异常：{backupException.Message}",
                backupException);
        }
    }

    private void ReplaceRuntime(string modelPath)
    {
        var runtime = new OnnxRuntimeInfer(CreateInferOptions(modelPath));

        lock (_syncRoot)
        {
            var oldRuntime = _runtime;
            _runtime = runtime;
            oldRuntime?.Dispose();
        }
    }

    private OnnxRuntimeInfer GetRuntime()
    {
        lock (_syncRoot)
        {
            return _runtime ?? throw new InvalidOperationException("ONNX 模型尚未加载，请先调用 Start 或 Reload。");
        }
    }

    private YoloInferOptions CreateInferOptions(string modelPath)
        => new(
            modelPath,
            _options.InputWidth,
            _options.InputHeight,
            _options.ConfidenceThreshold,
            _options.NmsThreshold,
            _options.Labels,
            _options.UseGpu,
            _options.UseLetterBox);

    private void StartWatcher()
    {
        var directory = Path.GetDirectoryName(_options.ModelPath);
        var fileName = Path.GetFileName(_options.ModelPath);
        if (string.IsNullOrWhiteSpace(directory) || string.IsNullOrWhiteSpace(fileName))
        {
            throw new InvalidOperationException("主模型路径无效，无法启动文件监听。");
        }

        Directory.CreateDirectory(directory);

        _watcher?.Dispose();
        _watcher = new FileSystemWatcher(directory, fileName)
        {
            NotifyFilter = NotifyFilters.FileName
                         | NotifyFilters.LastWrite
                         | NotifyFilters.CreationTime
                         | NotifyFilters.Size
        };

        _watcher.Changed += OnModelFileChanged;
        _watcher.Created += OnModelFileChanged;
        _watcher.Renamed += OnModelFileChanged;
        _watcher.Deleted += OnModelFileChanged;
        _watcher.EnableRaisingEvents = true;
    }

    private void OnModelFileChanged(object sender, FileSystemEventArgs e)
    {
        var debounce = _options.WatchDebounceInterval ?? TimeSpan.FromMilliseconds(800);
        _reloadTimer.Change(debounce, Timeout.InfiniteTimeSpan);
    }

    private void ReloadFromWatcher()
    {
        if (_disposed)
        {
            return;
        }

        try
        {
            Reload();
        }
        catch (Exception ex)
        {
            var result = new ModelLoadResult(
                false,
                _options.ModelPath,
                ModelLoadSource.Primary,
                "",
                DateTimeOffset.Now,
                $"模型热加载异常：{ex.Message}",
                ex);

            LastLoadResult = result;
            ModelLoadFailed?.Invoke(this, new ModelReloadedEventArgs(result));
        }
    }

    private void RaiseResult(ModelLoadResult result)
    {
        var args = new ModelReloadedEventArgs(result);
        if (result.Success)
        {
            ModelReloaded?.Invoke(this, args);
        }
        else
        {
            ModelLoadFailed?.Invoke(this, args);
        }
    }

    private static void ValidateModelFile(string modelPath, string? expectedMd5)
    {
        if (!File.Exists(modelPath))
        {
            throw new FileNotFoundException("ONNX 模型文件不存在。", modelPath);
        }

        var fileInfo = new FileInfo(modelPath);
        if (fileInfo.Length <= 0)
        {
            throw new InvalidDataException($"ONNX 模型文件为空或损坏：{modelPath}");
        }

        using (File.Open(modelPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
        {
        }

        if (!string.IsNullOrWhiteSpace(expectedMd5))
        {
            var actualMd5 = ComputeMd5(modelPath);
            if (!string.Equals(actualMd5, expectedMd5, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidDataException($"ONNX 模型 MD5 校验失败。Expected={expectedMd5}, Actual={actualMd5}");
            }
        }
    }

    private string FindBackupModel()
    {
        if (!Directory.Exists(_options.BackupModelDirectory))
        {
            throw new DirectoryNotFoundException($"备用模型目录不存在：{_options.BackupModelDirectory}");
        }

        var backupModel = Directory.EnumerateFiles(_options.BackupModelDirectory, "*.onnx", SearchOption.TopDirectoryOnly)
            .Select(path => new FileInfo(path))
            .Where(file => file.Length > 0)
            .OrderByDescending(file => file.LastWriteTimeUtc)
            .FirstOrDefault();

        return backupModel?.FullName
            ?? throw new FileNotFoundException($"备用模型目录没有可用 ONNX 文件：{_options.BackupModelDirectory}");
    }

    private static ModelHotLoaderOptions ValidateOptions(ModelHotLoaderOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        if (string.IsNullOrWhiteSpace(options.ModelPath))
        {
            throw new ArgumentException("主模型路径不能为空。", nameof(options));
        }

        if (string.IsNullOrWhiteSpace(options.BackupModelDirectory))
        {
            throw new ArgumentException("备用模型目录不能为空。", nameof(options));
        }

        if (options.InputWidth <= 0 || options.InputHeight <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(options), "模型输入宽高必须大于 0。");
        }

        return options;
    }
}

using System.Collections.Concurrent;
using System.Threading.Channels;
using VisionEngine.CameraCommon;

namespace VisionEngine.Service;

/// <summary>
/// 图片写盘格式。
/// </summary>
public enum ImageWriteFormat
{
    Bmp,
    Jpeg,
    Png
}

/// <summary>
/// 异步图片写入选项。
/// </summary>
public sealed record AsyncImageWriterOptions(
    string RootDirectory,
    int QueueCapacity = 1000,
    int WorkerCount = 2,
    ImageWriteFormat DefaultFormat = ImageWriteFormat.Bmp,
    bool CreateDateDirectory = true);

/// <summary>
/// 单张图片写入请求。
/// </summary>
public sealed record ImageWriteRequest(
    byte[] ImageBytes,
    string TraceId,
    string CameraId,
    bool IsNg,
    string? RelativeDirectory = null,
    ImageWriteFormat? Format = null,
    DateTimeOffset? Timestamp = null);

/// <summary>
/// 图片写入完成结果。
/// </summary>
public sealed record ImageWriteResult(
    bool Success,
    string FilePath,
    string TraceId,
    long FileSizeBytes,
    DateTimeOffset FinishedAt,
    string Message,
    Exception? Exception = null);

/// <summary>
/// 异步写盘统计。
/// </summary>
public sealed record AsyncImageWriterStats(
    long EnqueuedCount,
    long WrittenCount,
    long FailedCount,
    long DroppedCount);

/// <summary>
/// 图片异步落盘服务。检测主流程只入队，不等待磁盘 IO，后台多消费者并发写入。
/// </summary>
public sealed class AsyncImageWriter : IAsyncDisposable
{
    private readonly AsyncImageWriterOptions _options;
    private readonly Channel<ImageWriteRequest> _queue;
    private readonly ConcurrentDictionary<string, SemaphoreSlim> _fileLocks = new(StringComparer.OrdinalIgnoreCase);
    private readonly CancellationTokenSource _stopCts = new();
    private readonly List<Task> _workers = [];
    private long _enqueuedCount;
    private long _writtenCount;
    private long _failedCount;
    private long _droppedCount;
    private bool _started;

    public AsyncImageWriter(AsyncImageWriterOptions options)
    {
        _options = ValidateOptions(options);
        Directory.CreateDirectory(_options.RootDirectory);
        _queue = Channel.CreateBounded<ImageWriteRequest>(new BoundedChannelOptions(_options.QueueCapacity)
        {
            FullMode = BoundedChannelFullMode.DropWrite,
            SingleReader = false,
            SingleWriter = false
        });
    }

    public event EventHandler<ImageWriteResult>? ImageWritten;

    public event EventHandler<ImageWriteResult>? ImageWriteFailed;

    public AsyncImageWriterStats Stats => new(
        Interlocked.Read(ref _enqueuedCount),
        Interlocked.Read(ref _writtenCount),
        Interlocked.Read(ref _failedCount),
        Interlocked.Read(ref _droppedCount));

    public void Start()
    {
        if (_started)
        {
            return;
        }

        _started = true;
        for (var i = 0; i < _options.WorkerCount; i++)
        {
            _workers.Add(Task.Run(() => WriteLoopAsync(_stopCts.Token), CancellationToken.None));
        }
    }

    public bool TryEnqueue(CameraFrame frame, bool isNg, string traceId, string? relativeDirectory = null, ImageWriteFormat? format = null)
    {
        ArgumentNullException.ThrowIfNull(frame);
        var request = new ImageWriteRequest(frame.Data, traceId, frame.CameraId, isNg, relativeDirectory, format, frame.Timestamp);
        return TryEnqueue(request);
    }

    public bool TryEnqueue(ImageWriteRequest request)
    {
        ValidateRequest(request);
        if (!_started)
        {
            Start();
        }

        if (_queue.Writer.TryWrite(request))
        {
            Interlocked.Increment(ref _enqueuedCount);
            return true;
        }

        Interlocked.Increment(ref _droppedCount);
        return false;
    }

    public async Task EnqueueAsync(ImageWriteRequest request, CancellationToken cancellationToken = default)
    {
        ValidateRequest(request);
        if (!_started)
        {
            Start();
        }

        await _queue.Writer.WriteAsync(request, cancellationToken);
        Interlocked.Increment(ref _enqueuedCount);
    }

    public async Task StopAsync(CancellationToken cancellationToken = default)
    {
        if (!_started)
        {
            return;
        }

        _queue.Writer.TryComplete();
        await _stopCts.CancelAsync();

        try
        {
            await Task.WhenAll(_workers).WaitAsync(cancellationToken);
        }
        catch (OperationCanceledException)
        {
        }
    }

    public async ValueTask DisposeAsync()
    {
        await StopAsync();
        _stopCts.Dispose();

        foreach (var item in _fileLocks.Values)
        {
            item.Dispose();
        }
    }

    private async Task WriteLoopAsync(CancellationToken cancellationToken)
    {
        await foreach (var request in _queue.Reader.ReadAllAsync(cancellationToken))
        {
            var targetPath = BuildTargetPath(request);
            var fileLock = _fileLocks.GetOrAdd(targetPath, _ => new SemaphoreSlim(1, 1));

            await fileLock.WaitAsync(cancellationToken);
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(targetPath)!);
                await File.WriteAllBytesAsync(targetPath, request.ImageBytes, cancellationToken);
                var fileInfo = new FileInfo(targetPath);
                Interlocked.Increment(ref _writtenCount);

                ImageWritten?.Invoke(this, new ImageWriteResult(
                    true,
                    targetPath,
                    request.TraceId,
                    fileInfo.Length,
                    DateTimeOffset.Now,
                    "图片异步写入完成。"));
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                Interlocked.Increment(ref _failedCount);
                ImageWriteFailed?.Invoke(this, new ImageWriteResult(
                    false,
                    targetPath,
                    request.TraceId,
                    0,
                    DateTimeOffset.Now,
                    $"图片异步写入失败：{ex.Message}",
                    ex));
            }
            finally
            {
                fileLock.Release();
            }
        }
    }

    private string BuildTargetPath(ImageWriteRequest request)
    {
        var timestamp = request.Timestamp ?? DateTimeOffset.Now;
        var format = request.Format ?? _options.DefaultFormat;
        var extension = format switch
        {
            ImageWriteFormat.Bmp => ".bmp",
            ImageWriteFormat.Jpeg => ".jpg",
            ImageWriteFormat.Png => ".png",
            _ => ".bmp"
        };

        var category = request.IsNg ? "NG" : "OK";
        var parts = new List<string> { _options.RootDirectory };
        if (_options.CreateDateDirectory)
        {
            parts.Add(timestamp.ToString("yyyyMMdd"));
        }

        parts.Add(category);
        if (!string.IsNullOrWhiteSpace(request.RelativeDirectory))
        {
            parts.Add(MakeSafePathPart(request.RelativeDirectory));
        }

        var directory = Path.Combine(parts.ToArray());
        var fileName = $"{timestamp:HHmmssfff}_{MakeSafeFileName(request.TraceId)}_{MakeSafeFileName(request.CameraId)}{extension}";
        return Path.Combine(directory, fileName);
    }

    private static AsyncImageWriterOptions ValidateOptions(AsyncImageWriterOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        if (string.IsNullOrWhiteSpace(options.RootDirectory))
        {
            throw new ArgumentException("图片写入根目录不能为空。", nameof(options));
        }

        if (options.QueueCapacity <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(options), "图片写入队列容量必须大于 0。");
        }

        if (options.WorkerCount <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(options), "图片写入后台线程数必须大于 0。");
        }

        return options;
    }

    private static void ValidateRequest(ImageWriteRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (request.ImageBytes.Length == 0)
        {
            throw new ArgumentException("图片数据不能为空。", nameof(request));
        }

        if (string.IsNullOrWhiteSpace(request.TraceId))
        {
            throw new ArgumentException("追溯号不能为空。", nameof(request));
        }

        if (string.IsNullOrWhiteSpace(request.CameraId))
        {
            throw new ArgumentException("相机编号不能为空。", nameof(request));
        }
    }

    private static string MakeSafePathPart(string value)
        => value.Replace('/', Path.DirectorySeparatorChar).Replace('\\', Path.DirectorySeparatorChar);

    private static string MakeSafeFileName(string value)
    {
        var invalid = Path.GetInvalidFileNameChars();
        return new string(value.Select(ch => invalid.Contains(ch) ? '_' : ch).ToArray());
    }
}

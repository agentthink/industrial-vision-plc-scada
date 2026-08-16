using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace VisionPLC.Fusion.SimResource;

public sealed class VirtualCameraImageLoop
{
    private readonly string[] _imageFiles;
    private int _index;

    public VirtualCameraImageLoop(string imageDirectory)
    {
        if (!Directory.Exists(imageDirectory))
        {
            throw new DirectoryNotFoundException(imageDirectory);
        }

        _imageFiles = Directory.EnumerateFiles(imageDirectory, "*.*", SearchOption.TopDirectoryOnly)
            .Where(file => file.EndsWith(".jpg", StringComparison.OrdinalIgnoreCase)
                || file.EndsWith(".jpeg", StringComparison.OrdinalIgnoreCase)
                || file.EndsWith(".png", StringComparison.OrdinalIgnoreCase)
                || file.EndsWith(".bmp", StringComparison.OrdinalIgnoreCase))
            .OrderBy(file => file, StringComparer.OrdinalIgnoreCase)
            .ToArray();

        if (_imageFiles.Length == 0)
        {
            throw new InvalidOperationException($"No test images found in {imageDirectory}");
        }
    }

    public string ReadNextImagePath()
    {
        var current = _imageFiles[_index];
        _index = (_index + 1) % _imageFiles.Length;
        return current;
    }

    public async IAsyncEnumerable<string> StartAsync(
        TimeSpan interval,
        [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            yield return ReadNextImagePath();
            await Task.Delay(interval, cancellationToken).ConfigureAwait(false);
        }
    }
}

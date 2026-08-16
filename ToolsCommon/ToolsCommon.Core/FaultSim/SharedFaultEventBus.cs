using System.Text.Json;

namespace ToolsCommon.Core.FaultSim;

public sealed record SharedFaultEvent(
    string EventId,
    string Kind,
    string DisplayName,
    string LevelText,
    string StateText,
    string LinkageAction,
    bool Active,
    DateTimeOffset OccurredAt);

public sealed class SharedFaultEventBus
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public string EventFilePath { get; }

    public SharedFaultEventBus(string? eventFilePath = null)
    {
        EventFilePath = eventFilePath ?? Path.Combine(FindProjectCodeRoot(), "Runtime", "FaultSim", "fault_events.jsonl");
    }

    public void Publish(SharedFaultEvent faultEvent)
    {
        var directory = Path.GetDirectoryName(EventFilePath);
        if (!string.IsNullOrWhiteSpace(directory))
        {
            Directory.CreateDirectory(directory);
        }

        var line = JsonSerializer.Serialize(faultEvent, JsonOptions) + Environment.NewLine;
        File.AppendAllText(EventFilePath, line);
    }

    public IReadOnlyList<SharedFaultEvent> ReadAll()
    {
        if (!File.Exists(EventFilePath))
        {
            return [];
        }

        var result = new List<SharedFaultEvent>();
        using var stream = new FileStream(EventFilePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        using var reader = new StreamReader(stream);
        while (reader.ReadLine() is { } line)
        {
            if (string.IsNullOrWhiteSpace(line))
            {
                continue;
            }

            try
            {
                var item = JsonSerializer.Deserialize<SharedFaultEvent>(line, JsonOptions);
                if (item is not null)
                {
                    result.Add(item);
                }
            }
            catch (JsonException)
            {
                // 可能读取到正在追加的半行，下一轮定时读取会再次处理。
            }
        }

        return result;
    }

    private static string FindProjectCodeRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            if (directory.Name.Equals("Code", StringComparison.OrdinalIgnoreCase))
            {
                return directory.FullName;
            }

            directory = directory.Parent;
        }

        return @"D:\work\VisionPLC Fusion\Code";
    }
}

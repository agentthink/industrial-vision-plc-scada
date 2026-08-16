namespace VisionPLC.CommonCore.BusinessCommon;

/// <summary>
/// 三权限等级。
/// </summary>
public enum PermissionLevel
{
    Operator = 1,
    Engineer = 2,
    Administrator = 3
}

/// <summary>
/// 权限校验上下文。
/// </summary>
public sealed record PermissionContext(string UserId, PermissionLevel Level, string OperationCode);

/// <summary>
/// 权限校验器。
/// </summary>
public interface IPermissionChecker
{
    bool HasPermission(PermissionContext context, PermissionLevel requiredLevel);
}

/// <summary>
/// 默认权限校验器，按等级大小判断是否允许操作。
/// </summary>
public sealed class DefaultPermissionChecker : IPermissionChecker
{
    public bool HasPermission(PermissionContext context, PermissionLevel requiredLevel)
        => context.Level >= requiredLevel;
}

/// <summary>
/// 操作审计记录。
/// </summary>
public sealed record AuditRecord(string UserId, string OperationCode, string Description, DateTimeOffset Timestamp);

/// <summary>
/// 操作审计接口。
/// </summary>
public interface IAuditWriter
{
    Task WriteAsync(AuditRecord record, CancellationToken cancellationToken = default);
}

/// <summary>
/// 内存审计写入器，用于 Demo 和测试。
/// </summary>
public sealed class InMemoryAuditWriter : IAuditWriter
{
    public List<AuditRecord> Records { get; } = [];

    public Task WriteAsync(AuditRecord record, CancellationToken cancellationToken = default)
    {
        Records.Add(record);
        return Task.CompletedTask;
    }
}

/// <summary>
/// 报警等级。
/// </summary>
public enum AlarmLevel
{
    Info,
    Warning,
    Error,
    Critical
}

/// <summary>
/// 报警基础模型。
/// </summary>
public sealed record AlarmBase(string Code, AlarmLevel Level, string Message, DateTimeOffset OccurredAt, bool IsRecovered = false);

/// <summary>
/// 报警处理器接口。
/// </summary>
public interface IAlarmHandler
{
    Task RaiseAsync(AlarmBase alarm, CancellationToken cancellationToken = default);

    Task RecoverAsync(string alarmCode, CancellationToken cancellationToken = default);
}

/// <summary>
/// 内存报警处理器。
/// </summary>
public sealed class InMemoryAlarmHandler : IAlarmHandler
{
    private readonly Dictionary<string, AlarmBase> _alarms = new(StringComparer.OrdinalIgnoreCase);

    public IReadOnlyCollection<AlarmBase> ActiveAlarms => _alarms.Values.Where(x => !x.IsRecovered).ToArray();

    public Task RaiseAsync(AlarmBase alarm, CancellationToken cancellationToken = default)
    {
        _alarms[alarm.Code] = alarm;
        return Task.CompletedTask;
    }

    public Task RecoverAsync(string alarmCode, CancellationToken cancellationToken = default)
    {
        if (_alarms.TryGetValue(alarmCode, out var alarm))
        {
            _alarms[alarmCode] = alarm with { IsRecovered = true };
        }

        return Task.CompletedTask;
    }
}

/// <summary>
/// 配方通用模型。
/// </summary>
public sealed record RecipeBase(
    string RecipeId,
    string ProductName,
    string ModelPath,
    float ConfidenceThreshold,
    IReadOnlyDictionary<string, string> PlcPointMap);

/// <summary>
/// 配方选择器。
/// </summary>
public sealed class RecipeSelector
{
    private readonly Dictionary<string, RecipeBase> _recipes;

    public RecipeSelector(IEnumerable<RecipeBase> recipes)
    {
        _recipes = recipes.ToDictionary(x => x.RecipeId, StringComparer.OrdinalIgnoreCase);
    }

    public RecipeBase GetRequired(string recipeId)
    {
        return _recipes.TryGetValue(recipeId, out var recipe)
            ? recipe
            : throw new KeyNotFoundException($"配方不存在：{recipeId}");
    }
}

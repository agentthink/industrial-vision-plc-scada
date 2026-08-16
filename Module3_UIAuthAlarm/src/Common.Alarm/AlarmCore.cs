using Common.Log;
using MySqlConnector;
using OfficeOpenXml;

namespace Common.Alarm;

public enum AlarmSeverity
{
    Warning = 1,
    DeviceFault = 2,
    EmergencyStop = 3
}

public enum AlarmState
{
    Active,
    Recovered
}

public enum FaultSimulationScene
{
    PlcDisconnected,
    CameraOffline,
    DiskSpaceLow,
    EmergencyStop
}

public sealed record AlarmRecord(
    string AlarmCode,
    AlarmSeverity Severity,
    string StationCode,
    string FaultType,
    string Message,
    string OperatorAccount,
    DateTimeOffset TriggeredAt,
    AlarmState State,
    DateTimeOffset? RecoveredAt = null);

public sealed record AlarmQuery(DateTimeOffset? StartTime, DateTimeOffset? EndTime, string? StationCode, AlarmSeverity? Severity, string? FaultType);

public interface IAlarmRepository
{
    Task AddAsync(AlarmRecord alarm, CancellationToken cancellationToken = default);

    Task UpdateAsync(AlarmRecord alarm, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<AlarmRecord>> QueryAsync(AlarmQuery query, CancellationToken cancellationToken = default);
}

public interface IAlarmNotifier
{
    Task NotifyAsync(AlarmRecord alarm, CancellationToken cancellationToken = default);
}

public sealed class InMemoryAlarmRepository : IAlarmRepository
{
    private readonly List<AlarmRecord> _items = [];

    public IReadOnlyList<AlarmRecord> Items => _items.AsReadOnly();

    public Task AddAsync(AlarmRecord alarm, CancellationToken cancellationToken = default)
    {
        _items.Add(alarm);
        return Task.CompletedTask;
    }

    public Task UpdateAsync(AlarmRecord alarm, CancellationToken cancellationToken = default)
    {
        var index = _items.FindIndex(x => x.AlarmCode.Equals(alarm.AlarmCode, StringComparison.OrdinalIgnoreCase)
            && x.TriggeredAt == alarm.TriggeredAt);
        if (index >= 0)
        {
            _items[index] = alarm;
        }

        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<AlarmRecord>> QueryAsync(AlarmQuery query, CancellationToken cancellationToken = default)
    {
        var result = _items.Where(x =>
            (query.StartTime is null || x.TriggeredAt >= query.StartTime)
            && (query.EndTime is null || x.TriggeredAt <= query.EndTime)
            && (string.IsNullOrWhiteSpace(query.StationCode) || x.StationCode.Equals(query.StationCode, StringComparison.OrdinalIgnoreCase))
            && (query.Severity is null || x.Severity == query.Severity)
            && (string.IsNullOrWhiteSpace(query.FaultType) || x.FaultType.Equals(query.FaultType, StringComparison.OrdinalIgnoreCase)))
            .OrderByDescending(x => x.TriggeredAt)
            .ToArray();

        return Task.FromResult<IReadOnlyList<AlarmRecord>>(result);
    }
}

public sealed class MySqlAlarmRepository : IAlarmRepository
{
    private readonly string _connectionString;

    public MySqlAlarmRepository(string connectionString)
    {
        _connectionString = connectionString;
    }

    public async Task AddAsync(AlarmRecord alarm, CancellationToken cancellationToken = default)
    {
        const string sql = """
            INSERT INTO auth_alarm_records
            (alarm_code, severity, station_code, fault_type, message, operator_account, triggered_at, state, recovered_at)
            VALUES
            (@alarm_code, @severity, @station_code, @fault_type, @message, @operator_account, @triggered_at, @state, @recovered_at);
            """;

        await using var connection = new MySqlConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);
        await using var command = new MySqlCommand(sql, connection);
        FillParameters(command, alarm);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task UpdateAsync(AlarmRecord alarm, CancellationToken cancellationToken = default)
    {
        const string sql = """
            UPDATE auth_alarm_records
            SET state = @state, recovered_at = @recovered_at
            WHERE alarm_code = @alarm_code;
            """;

        await using var connection = new MySqlConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);
        await using var command = new MySqlCommand(sql, connection);
        command.Parameters.AddWithValue("@alarm_code", alarm.AlarmCode);
        command.Parameters.AddWithValue("@state", alarm.State.ToString());
        command.Parameters.AddWithValue("@recovered_at", alarm.RecoveredAt?.LocalDateTime);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<AlarmRecord>> QueryAsync(AlarmQuery query, CancellationToken cancellationToken = default)
    {
        const string sql = """
            SELECT alarm_code, severity, station_code, fault_type, message, operator_account, triggered_at, state, recovered_at
            FROM auth_alarm_records
            WHERE (@start_time IS NULL OR triggered_at >= @start_time)
              AND (@end_time IS NULL OR triggered_at <= @end_time)
              AND (@station_code IS NULL OR station_code = @station_code)
              AND (@severity IS NULL OR severity = @severity)
              AND (@fault_type IS NULL OR fault_type = @fault_type)
            ORDER BY triggered_at DESC
            LIMIT 2000;
            """;

        var items = new List<AlarmRecord>();
        await using var connection = new MySqlConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);
        await using var command = new MySqlCommand(sql, connection);
        command.Parameters.AddWithValue("@start_time", query.StartTime?.LocalDateTime);
        command.Parameters.AddWithValue("@end_time", query.EndTime?.LocalDateTime);
        command.Parameters.AddWithValue("@station_code", string.IsNullOrWhiteSpace(query.StationCode) ? null : query.StationCode);
        command.Parameters.AddWithValue("@severity", query.Severity?.ToString());
        command.Parameters.AddWithValue("@fault_type", string.IsNullOrWhiteSpace(query.FaultType) ? null : query.FaultType);

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            items.Add(new AlarmRecord(
                reader.GetString("alarm_code"),
                Enum.Parse<AlarmSeverity>(reader.GetString("severity")),
                reader.GetString("station_code"),
                reader.GetString("fault_type"),
                reader.GetString("message"),
                reader.GetString("operator_account"),
                new DateTimeOffset(reader.GetDateTime("triggered_at")),
                Enum.Parse<AlarmState>(reader.GetString("state")),
                reader.IsDBNull(reader.GetOrdinal("recovered_at")) ? null : new DateTimeOffset(reader.GetDateTime("recovered_at"))));
        }

        return items;
    }

    private static void FillParameters(MySqlCommand command, AlarmRecord alarm)
    {
        command.Parameters.AddWithValue("@alarm_code", alarm.AlarmCode);
        command.Parameters.AddWithValue("@severity", alarm.Severity.ToString());
        command.Parameters.AddWithValue("@station_code", alarm.StationCode);
        command.Parameters.AddWithValue("@fault_type", alarm.FaultType);
        command.Parameters.AddWithValue("@message", alarm.Message);
        command.Parameters.AddWithValue("@operator_account", alarm.OperatorAccount);
        command.Parameters.AddWithValue("@triggered_at", alarm.TriggeredAt.LocalDateTime);
        command.Parameters.AddWithValue("@state", alarm.State.ToString());
        command.Parameters.AddWithValue("@recovered_at", alarm.RecoveredAt?.LocalDateTime);
    }
}

public sealed class CompositeAlarmNotifier : IAlarmNotifier
{
    private readonly IReadOnlyList<IAlarmNotifier> _items;

    public CompositeAlarmNotifier(params IAlarmNotifier[] items)
    {
        _items = items;
    }

    public async Task NotifyAsync(AlarmRecord alarm, CancellationToken cancellationToken = default)
    {
        foreach (var item in _items)
        {
            await item.NotifyAsync(alarm, cancellationToken);
        }
    }
}

public sealed class InMemoryAlarmNotifier : IAlarmNotifier
{
    private readonly List<AlarmRecord> _items = [];

    public IReadOnlyList<AlarmRecord> Items => _items.AsReadOnly();

    public Task NotifyAsync(AlarmRecord alarm, CancellationToken cancellationToken = default)
    {
        _items.Add(alarm);
        return Task.CompletedTask;
    }
}

public sealed class AlarmService
{
    private readonly IAlarmRepository _repository;
    private readonly IAlarmNotifier _notifier;
    private readonly AuditService? _auditService;
    private readonly List<AlarmRecord> _activeAlarms = [];

    public AlarmService(IAlarmRepository repository, IAlarmNotifier notifier, AuditService? auditService = null)
    {
        _repository = repository;
        _notifier = notifier;
        _auditService = auditService;
    }

    public IReadOnlyList<AlarmRecord> ActiveAlarms => _activeAlarms.AsReadOnly();

    public async Task<AlarmRecord> TriggerAsync(
        AlarmSeverity severity,
        string stationCode,
        string faultType,
        string message,
        string operatorAccount,
        CancellationToken cancellationToken = default)
    {
        var alarm = new AlarmRecord(
            BuildAlarmCode(severity, stationCode, faultType),
            severity,
            stationCode,
            faultType,
            message,
            operatorAccount,
            DateTimeOffset.Now,
            AlarmState.Active);

        _activeAlarms.Add(alarm);
        await _repository.AddAsync(alarm, cancellationToken);
        await _notifier.NotifyAsync(alarm, cancellationToken);

        if (_auditService is not null)
        {
            await _auditService.RecordParameterChangeAsync(
                operatorAccount,
                operatorAccount,
                "ALARM_TRIGGER",
                stationCode,
                faultType,
                "Normal",
                alarm.Severity.ToString(),
                cancellationToken);
        }

        return alarm;
    }

    public async Task<bool> ResetAsync(string alarmCode, string operatorAccount, CancellationToken cancellationToken = default)
    {
        var index = _activeAlarms.FindIndex(x => x.AlarmCode.Equals(alarmCode, StringComparison.OrdinalIgnoreCase));
        if (index < 0)
        {
            return false;
        }

        var recovered = _activeAlarms[index] with { State = AlarmState.Recovered, RecoveredAt = DateTimeOffset.Now };
        _activeAlarms.RemoveAt(index);
        await _repository.UpdateAsync(recovered, cancellationToken);

        if (_auditService is not null)
        {
            await _auditService.RecordParameterChangeAsync(
                operatorAccount,
                operatorAccount,
                "ALARM_RESET",
                recovered.StationCode,
                recovered.AlarmCode,
                "Active",
                "Recovered",
                cancellationToken);
        }

        return true;
    }

    public Task<IReadOnlyList<AlarmRecord>> QueryHistoryAsync(AlarmQuery query, CancellationToken cancellationToken = default)
        => _repository.QueryAsync(query, cancellationToken);

    private static string BuildAlarmCode(AlarmSeverity severity, string stationCode, string faultType)
        => $"M3-{(int)severity}-{stationCode}-{faultType}-{DateTime.Now:HHmmssfff}";
}

public sealed class FaultSimulationService
{
    private readonly AlarmService _alarmService;

    public FaultSimulationService(AlarmService alarmService)
    {
        _alarmService = alarmService;
    }

    public Task<AlarmRecord> TriggerAsync(
        FaultSimulationScene scene,
        string stationCode,
        string operatorAccount,
        CancellationToken cancellationToken = default)
    {
        var (severity, faultType, message) = scene switch
        {
            FaultSimulationScene.PlcDisconnected => (AlarmSeverity.DeviceFault, "PLC_OFFLINE", "PLC通信断线，检测结果进入缓存等待补发。"),
            FaultSimulationScene.CameraOffline => (AlarmSeverity.DeviceFault, "CAMERA_OFFLINE", "相机离线，当前工位停止采图。"),
            FaultSimulationScene.DiskSpaceLow => (AlarmSeverity.Warning, "DISK_LOW", "磁盘存储空间不足，请及时清理历史图像。"),
            FaultSimulationScene.EmergencyStop => (AlarmSeverity.EmergencyStop, "E_STOP", "设备急停触发，视觉系统执行联锁停机。"),
            _ => (AlarmSeverity.Warning, "UNKNOWN", "未知仿真故障。")
        };

        return _alarmService.TriggerAsync(severity, stationCode, faultType, message, operatorAccount, cancellationToken);
    }
}

public sealed class AlarmExcelExporter
{
    public void Export(string filePath, IEnumerable<AlarmRecord> alarms)
    {
        ExcelPackage.License.SetNonCommercialPersonal("VisionPLC Fusion");
        using var package = new ExcelPackage();
        var sheet = package.Workbook.Worksheets.Add("Alarms");
        var headers = new[] { "报警编码", "等级", "工位", "故障类型", "消息", "操作人", "触发时间", "状态", "恢复时间" };
        for (var i = 0; i < headers.Length; i++)
        {
            sheet.Cells[1, i + 1].Value = headers[i];
        }

        var row = 2;
        foreach (var alarm in alarms)
        {
            sheet.Cells[row, 1].Value = alarm.AlarmCode;
            sheet.Cells[row, 2].Value = alarm.Severity.ToString();
            sheet.Cells[row, 3].Value = alarm.StationCode;
            sheet.Cells[row, 4].Value = alarm.FaultType;
            sheet.Cells[row, 5].Value = alarm.Message;
            sheet.Cells[row, 6].Value = alarm.OperatorAccount;
            sheet.Cells[row, 7].Value = alarm.TriggeredAt.LocalDateTime.ToString("yyyy-MM-dd HH:mm:ss");
            sheet.Cells[row, 8].Value = alarm.State.ToString();
            sheet.Cells[row, 9].Value = alarm.RecoveredAt?.LocalDateTime.ToString("yyyy-MM-dd HH:mm:ss");
            row++;
        }

        Directory.CreateDirectory(Path.GetDirectoryName(filePath)!);
        package.SaveAs(new FileInfo(filePath));
    }
}

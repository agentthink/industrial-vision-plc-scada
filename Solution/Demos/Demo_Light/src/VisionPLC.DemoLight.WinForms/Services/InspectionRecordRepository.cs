using VisionPLC.CommonCore.DataStorage;
using VisionPLC.DemoLight.WinForms.Models;

namespace VisionPLC.DemoLight.WinForms.Services;

/// <summary>
/// 检测记录仓储，轻量版只负责写入和读取最近记录。
/// </summary>
internal sealed class InspectionRecordRepository
{
    private readonly IDatabaseExecutor _databaseExecutor;

    public InspectionRecordRepository(IDatabaseExecutor databaseExecutor)
    {
        _databaseExecutor = databaseExecutor;
    }

    public Task AddAsync(InspectionRecord record, CancellationToken cancellationToken = default)
    {
        return _databaseExecutor.ExecuteNonQueryAsync("""
            INSERT INTO InspectionRecords(TraceId, FrameId, IsOk, DefectCode, CycleTimeMs, Message, CreatedAt)
            VALUES(@TraceId, @FrameId, @IsOk, @DefectCode, @CycleTimeMs, @Message, @CreatedAt);
            """,
            new Dictionary<string, object?>
            {
                ["TraceId"] = record.TraceId,
                ["FrameId"] = record.FrameId,
                ["IsOk"] = record.IsOk ? 1 : 0,
                ["DefectCode"] = record.DefectCode,
                ["CycleTimeMs"] = record.CycleTimeMilliseconds,
                ["Message"] = record.Message,
                ["CreatedAt"] = record.CreatedAt.LocalDateTime
            },
            cancellationToken);
    }

    public async Task<IReadOnlyList<InspectionRecord>> GetLatestAsync(int count, CancellationToken cancellationToken = default)
    {
        var rows = await _databaseExecutor.QueryAsync("""
            SELECT TraceId, FrameId, IsOk, DefectCode, CycleTimeMs, Message, CreatedAt
            FROM InspectionRecords
            ORDER BY Id DESC
            LIMIT @Count;
            """,
            new Dictionary<string, object?> { ["Count"] = count },
            cancellationToken);

        return rows.Select(row => new InspectionRecord(
            Convert.ToString(row["TraceId"]) ?? string.Empty,
            Convert.ToString(row["FrameId"]) ?? string.Empty,
            Convert.ToInt32(row["IsOk"]) == 1,
            Convert.ToInt32(row["DefectCode"]),
            Convert.ToInt32(row["CycleTimeMs"]),
            Convert.ToString(row["Message"]) ?? string.Empty,
            new DateTimeOffset(Convert.ToDateTime(row["CreatedAt"])))).ToArray();
    }
}

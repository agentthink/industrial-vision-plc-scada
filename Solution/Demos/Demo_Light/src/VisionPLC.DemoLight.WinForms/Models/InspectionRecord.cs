namespace VisionPLC.DemoLight.WinForms.Models;

/// <summary>
/// 检测记录，只保留轻量演示闭环需要的字段。
/// </summary>
internal sealed record InspectionRecord(
    string TraceId,
    string FrameId,
    bool IsOk,
    int DefectCode,
    int CycleTimeMilliseconds,
    string Message,
    DateTimeOffset CreatedAt);

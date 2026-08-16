using System.Diagnostics;
using VisionPLC.CommonCore.Drivers.PlcDriver;
using VisionPLC.CommonCore.Drivers.VisionCaptureDriver;
using VisionPLC.CommonCore.VisionEngine;
using VisionPLC.DemoLight.WinForms.Models;

namespace VisionPLC.DemoLight.WinForms.Services;

/// <summary>
/// 虚拟产线流程：PLC 来料触发、相机取图、YOLO 检测、PLC 回写、MySQL 存储。
/// </summary>
internal sealed class VirtualProductionLine : IAsyncDisposable
{
    private readonly PlcDriverBase _plcDriver;
    private readonly VirtualModbusSlaveAdapter _modbusSlave;
    private readonly IVisionCaptureDriver _camera;
    private readonly IVisionInferenceEngine _visionEngine;
    private readonly InspectionRecordRepository _repository;
    private int _sequence;

    public VirtualProductionLine(
        PlcDriverBase plcDriver,
        VirtualModbusSlaveAdapter modbusSlave,
        IVisionCaptureDriver camera,
        IVisionInferenceEngine visionEngine,
        InspectionRecordRepository repository)
    {
        _plcDriver = plcDriver;
        _modbusSlave = modbusSlave;
        _camera = camera;
        _visionEngine = visionEngine;
        _repository = repository;
    }

    public async Task StartAsync(CancellationToken cancellationToken = default)
    {
        await _modbusSlave.StartAsync(cancellationToken);
        await _camera.OpenAsync(cancellationToken);
        await _visionEngine.LoadModelAsync(new YoloModelOptions(
            "SimResource\\Models\\demo_light_yolo.onnx",
            640,
            640,
            0.5f,
            0.45f,
            new Dictionary<int, string> { [0] = "Defect" }),
            cancellationToken);
    }

    public async Task<ProductionCycleResult> RunOneCycleAsync(CancellationToken cancellationToken = default)
    {
        _modbusSlave.TriggerIncoming();
        var signal = await _plcDriver.ReadSignalsAsync(cancellationToken);
        if (!signal.IncomingTrigger || signal.EmergencyStop)
        {
            throw new InvalidOperationException("虚拟 PLC 未触发来料，或产线处于急停状态。");
        }

        var stopwatch = Stopwatch.StartNew();
        var frame = await _camera.CaptureAsync(cancellationToken);
        var inference = await _visionEngine.InferAsync(frame, cancellationToken);
        stopwatch.Stop();

        var traceId = $"DL{DateTime.Now:yyyyMMddHHmmss}{Interlocked.Increment(ref _sequence):0000}";
        var defectCode = inference.IsOk ? 0 : 1001;
        var writeBack = new PlcInspectionWrite(inference.IsOk, defectCode, (int)stopwatch.ElapsedMilliseconds, traceId);
        await _plcDriver.WriteInspectionResultAsync(writeBack, cancellationToken);

        var record = new InspectionRecord(
            traceId,
            frame.FrameId,
            inference.IsOk,
            defectCode,
            (int)stopwatch.ElapsedMilliseconds,
            inference.Message,
            DateTimeOffset.Now);

        await _repository.AddAsync(record, cancellationToken);
        _modbusSlave.ResetIncoming();

        return new ProductionCycleResult(frame, inference, record);
    }

    public async ValueTask DisposeAsync()
    {
        await _camera.DisposeAsync();
        await _plcDriver.DisposeAsync();
    }
}

/// <summary>
/// 单次虚拟检测流程结果。
/// </summary>
internal sealed record ProductionCycleResult(
    ImageFrame Frame,
    VisionInferenceResult Inference,
    InspectionRecord Record);

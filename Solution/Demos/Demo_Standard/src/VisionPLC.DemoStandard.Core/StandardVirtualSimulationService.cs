using VisionPLC.CommonCore.Drivers.PlcDriver;
using VisionPLC.CommonCore.Drivers.VisionCaptureDriver;
using VisionPLC.CommonCore.VisionEngine;

namespace VisionPLC.DemoStandard.Core;

/// <summary>
/// 标准版虚拟产线仿真结果。
/// </summary>
public sealed record StandardSimulationResult(
    string BranchName,
    string TraceId,
    string PlcStationName,
    string CameraSource,
    bool IsOk,
    int DefectCode,
    string OcrText,
    double WidthMillimeter,
    double HeightMillimeter,
    int CycleTimeMilliseconds,
    string Message);

/// <summary>
/// 标准版和高端版共用的零硬件仿真服务，内置虚拟 PLC、虚拟相机和模拟 YOLO 推理。
/// </summary>
public sealed class StandardVirtualSimulationService : IAsyncDisposable
{
    private readonly InMemoryPlcDriver _plcDriver = new();
    private readonly IVisionCaptureDriver _camera;
    private readonly IVisionInferenceEngine _visionEngine;
    private readonly OcrMeasurementService _ocrMeasurement = new();
    private int _traceSequence;
    private bool _started;

    public StandardVirtualSimulationService(
        IEnumerable<ImageFrame>? frames = null,
        IVisionInferenceEngine? visionEngine = null)
    {
        _camera = new VirtualCameraDriver(frames ?? CreateDefaultFrames());
        _visionEngine = visionEngine ?? new SimulatedYoloInferenceEngine();
    }

    public bool IsStarted => _started;

    public async Task StartAsync(CancellationToken cancellationToken = default)
    {
        if (_started)
        {
            return;
        }

        await _plcDriver.ConnectAsync(new PlcConnectionOptions(PlcProtocol.ModbusTcp, "127.0.0.1", 502, 1), cancellationToken);
        await _camera.OpenAsync(cancellationToken);
        await _visionEngine.LoadModelAsync(new YoloModelOptions(
            "SimResource\\Models\\demo_standard_yolo.onnx",
            640,
            640,
            0.55f,
            0.45f,
            new Dictionary<int, string> { [0] = "Defect" }),
            cancellationToken);
        _started = true;
    }

    public async Task<StandardSimulationResult> RunOneCycleAsync(string branchName, CancellationToken cancellationToken = default)
    {
        await StartAsync(cancellationToken);

        var traceId = $"{branchName.ToUpperInvariant()}{DateTime.Now:yyyyMMddHHmmss}{Interlocked.Increment(ref _traceSequence):000}";
        var started = DateTimeOffset.Now;
        _plcDriver.SetBool("IncomingTrigger", true);
        var signal = await _plcDriver.ReadSignalsAsync(cancellationToken);
        if (!signal.IncomingTrigger || signal.EmergencyStop)
        {
            throw new InvalidOperationException("虚拟 PLC 未触发来料，或产线处于急停状态。");
        }

        var frame = await _camera.CaptureAsync(cancellationToken);
        var inference = await _visionEngine.InferAsync(frame, cancellationToken);
        var measurement = _ocrMeasurement.Measure(frame);
        var defectCode = inference.IsOk ? 0 : 1001;
        var cycleTime = Math.Max(1, (int)(DateTimeOffset.Now - started).TotalMilliseconds);

        await _plcDriver.WriteInspectionResultAsync(new PlcInspectionWrite(
            inference.IsOk,
            defectCode,
            cycleTime,
            traceId),
            cancellationToken);
        _plcDriver.SetBool("IncomingTrigger", false);

        return new StandardSimulationResult(
            branchName,
            traceId,
            "PLC-虚拟进料站",
            frame.Source,
            inference.IsOk,
            defectCode,
            measurement.Text,
            measurement.WidthMillimeter,
            measurement.HeightMillimeter,
            cycleTime,
            inference.Message);
    }

    public async ValueTask DisposeAsync()
    {
        await _camera.DisposeAsync();
        await _plcDriver.DisposeAsync();
    }

    private static IReadOnlyList<ImageFrame> CreateDefaultFrames()
    {
        return
        [
            new ImageFrame("STD_OK_001", [1, 2, 3], 640, 480, DateTimeOffset.Now, "SMT-OK-2026"),
            new ImageFrame("STD_NG_001", [1, 2, 3], 640, 480, DateTimeOffset.Now, "SMT-NG-DEFECT"),
            new ImageFrame("STD_OK_002", [1, 2, 3], 640, 480, DateTimeOffset.Now, "BATTERY-OK-2026")
        ];
    }
}

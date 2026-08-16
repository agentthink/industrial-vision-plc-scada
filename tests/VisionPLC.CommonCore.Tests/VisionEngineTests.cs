using VisionPLC.CommonCore.Drivers.VisionCaptureDriver;
using VisionPLC.CommonCore.VisionEngine;

namespace VisionPLC.CommonCore.Tests;

public sealed class VisionEngineTests
{
    [Fact]
    public async Task SimulatedYoloInferenceEngine_ReturnsNgWhenFrameSourceContainsNg()
    {
        var frame = new ImageFrame("F001", [1, 2, 3], 640, 480, DateTimeOffset.Now, "SMT_NG_001.jpg");
        var engine = new SimulatedYoloInferenceEngine();

        await engine.LoadModelAsync(new YoloModelOptions(
            "fake-yolo.onnx",
            640,
            640,
            0.5f,
            0.45f,
            new Dictionary<int, string> { [0] = "Defect" }));

        var result = await engine.InferAsync(frame);

        Assert.False(result.IsOk);
        Assert.Single(result.Detections);
        Assert.Equal("Defect", result.Detections[0].Label);
    }

    [Fact]
    public async Task VirtualCameraDriver_CanLoopFrames()
    {
        var frames = new[]
        {
            new ImageFrame("F001", [1], 1, 1, DateTimeOffset.Now, "OK"),
            new ImageFrame("F002", [2], 1, 1, DateTimeOffset.Now, "NG")
        };
        await using var camera = new VirtualCameraDriver(frames);

        await camera.OpenAsync();

        Assert.Equal("F001", (await camera.CaptureAsync()).FrameId);
        Assert.Equal("F002", (await camera.CaptureAsync()).FrameId);
        Assert.Equal("F001", (await camera.CaptureAsync()).FrameId);
    }
}

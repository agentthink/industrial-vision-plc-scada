# VisionEngine 对外 API 文档

## 1. 模块定位

`VisionEngine` 是 VisionPLC Fusion 的视觉算法公共类库，路径为 `CommonCore/VisionEngine`，面向三套 Demo 提供统一视觉能力：

- 虚拟/真实相机采集
- 多相机同步采集
- 图像预处理
- YOLO ONNX 推理与标注
- ONNX 模型热加载
- 图片异步落盘
- 磁盘监控与分级日志
- 标准版 OCR、尺寸测量、图片归档
- 高端版 HALCON、3D 点云接口预留

当前编译目标为 `.NET 8`，核心依赖包括 `OpenCvSharp4`、`Microsoft.ML.OnnxRuntime`、`SixLabors.ImageSharp`。

## 2. 相机采集 API

### 2.1 CameraManager

命名空间：`VisionEngine`

职责：统一管理真实相机和虚拟相机，向上层业务提供一致采集接口。

主要成员：

| API | 说明 |
| --- | --- |
| `CreateCamera(CameraRunMode mode, CameraDeviceOptions options)` | 根据模式创建真实/虚拟相机 |
| `Register(ICameraDevice device)` | 注册外部自定义相机设备 |
| `StartCameraAsync(string cameraId)` | 启动指定相机 |
| `StopCameraAsync(string cameraId)` | 停止指定相机 |
| `StartAllAsync()` | 启动全部相机 |
| `StopAllAsync()` | 停止全部相机 |
| `CaptureOnceAsync(string cameraId)` | 单相机抓取一帧 |
| `CaptureSynchronizedAsync(IReadOnlyCollection<string> cameraIds)` | 多相机同步采集并时间戳对齐 |
| `SnapshotLatestFrames()` | 获取多相机最近帧快照 |

### 2.2 ICameraDevice

命名空间：`VisionEngine.CameraCommon`

职责：相机统一抽象接口。

主要成员：

| API | 说明 |
| --- | --- |
| `CameraId` | 相机编号 |
| `IsRunning` | 是否运行中 |
| `Stats` | 采集统计，包含帧数和丢帧数 |
| `FrameReady` | 新帧到达事件 |
| `StartAsync()` | 启动后台采集 |
| `StopAsync()` | 停止后台采集 |
| `CaptureOnceAsync()` | 同步抓取一帧 |

### 2.3 VirtualCameraDevice

命名空间：`VisionEngine.VirtualCamera`

职责：循环读取 `SimResource` 图集，模拟工业相机自动上料。

能力：

- 顺序轮播图片
- 遍历结束自动重置
- 帧间隔可调
- 支持 2 到 4 路虚拟相机并行调度

### 2.4 RealCameraDevice

命名空间：`VisionEngine.RealCamera`

职责：通过 `OpenCvSharp.VideoCapture` 接入真实相机、USB 相机、RTSP 或视频文件。

## 3. 图像预处理 API

命名空间：`VisionEngine.ImagePreprocess`

核心类：`ImageHelper`

主要方法：

| API | 说明 |
| --- | --- |
| `ToGray(Mat source)` | 灰度转换 |
| `GaussianBlur(Mat source, int kernelSize)` | 高斯滤波 |
| `CropRoi(Mat source, Rect roi)` | ROI 裁剪 |
| `Threshold(Mat source, double threshold)` | 二值阈值分割 |
| `Resize(Mat source, int width, int height)` | 图像缩放 |
| `MatchTemplate(Mat source, Mat template)` | 模板匹配 |
| `Process(Mat source, ImagePreprocessOptions options)` | 对外统一预处理入口 |
| `Process(CameraFrame frame, ImagePreprocessOptions options)` | 相机帧预处理入口 |

## 4. YOLO ONNX 推理 API

命名空间：`VisionEngine.AiInfer`

### 4.1 OnnxRuntimeInfer

职责：封装 ONNX Runtime 推理流程。

能力：

- ONNX 模型加载
- CPU/GPU 推理模式
- LetterBox 输入预处理
- NCHW Tensor 构造
- YOLO 输出解码
- NMS 去重
- 推理耗时统计
- 原图绘制矩形框和类别置信度文本

### 4.2 YoloInferOptions

主要字段：

| 字段 | 说明 |
| --- | --- |
| `ModelPath` | ONNX 模型路径 |
| `InputWidth` / `InputHeight` | 模型输入尺寸 |
| `ConfidenceThreshold` | 置信度阈值 |
| `NmsThreshold` | NMS 阈值 |
| `Labels` | 类别字典 |
| `UseGpu` | 是否启用 GPU |
| `UseLetterBox` | 是否启用等比例缩放补边 |

### 4.3 YoloResult

输出内容：

- `Detections`：缺陷框列表
- `InferenceElapsed`：模型推理耗时
- `TotalElapsed`：总耗时
- `ImageWidth` / `ImageHeight`：原图尺寸
- `IsOk`：无缺陷时为 `true`

## 5. 模型热加载 API

命名空间：`VisionEngine.ModelManager`

核心类：`ModelHotLoader`

能力：

- 监听 `Models/Onnx` 模型文件变化
- 文件变更防抖
- 动态释放旧 `OnnxRuntimeInfer`
- 创建新 Runtime Session
- MD5 完整性校验
- 主模型损坏时自动加载 `BackupModel` 备用模型
- 触发 `ModelReloaded` / `ModelLoadFailed` 事件

典型调用：

```csharp
var loader = new ModelHotLoader(new ModelHotLoaderOptions(
    ModelPath: @"D:\work\VisionPLC Fusion\Code\CommonCore\VisionEngine\Models\Onnx\defect.onnx",
    BackupModelDirectory: @"D:\work\VisionPLC Fusion\Code\CommonCore\VisionEngine\BackupModel"));

loader.ModelReloaded += (_, e) => Console.WriteLine(e.Result.Message);
loader.Start();
```

## 6. 图片与日志服务 API

### 6.1 AsyncImageWriter

命名空间：`VisionEngine.Service`

职责：图片后台队列异步落盘，不阻塞主线检测流程。

能力：

- 有界队列
- 多 Worker 并发写入
- 写入锁控制
- OK/NG 分类存储
- 日期目录归档
- 写入成功/失败事件
- 统计入队、成功、失败、丢弃数量

### 6.2 DiskMonitor

命名空间：`VisionEngine.Service`

职责：监控磁盘使用率，超过阈值触发告警事件。

### 6.3 VisionFileLogger

职责：本地分级文件日志。

等级：

- `Debug`
- `Info`
- `Warn`
- `Error`
- `Fatal`

### 6.4 GlobalExceptionHandler

职责：统一捕获未处理异常。

捕获范围：

- `AppDomain.CurrentDomain.UnhandledException`
- `TaskScheduler.UnobservedTaskException`

## 7. 标准版扩展 API

编译条件：`STANDARD_VERSION` 或 `HIGHEND_VERSION`

### 7.1 OcrHelper

命名空间：`VisionEngine.Extend`

能力：

- OCR ROI 裁剪
- 灰度/二值预处理
- 字符候选区域分割
- 识别结果绘制
- 后续可替换为工业 OCR 引擎

### 7.2 MeasureHelper

能力：

- 像素到物理尺寸换算
- 最大轮廓测量
- YOLO 缺陷面积估算
- 缺陷等级判定：`Ok / Minor / Major / Critical`

### 7.3 ImageArchiveService

命名空间：`VisionEngine.FileArchive`

能力：

- 图片归档
- OK/NG 独立存储
- 定时清理过期图片
- 归档记录输出

## 8. 高端版扩展 API

编译条件：`HIGHEND_VERSION`

### 8.1 HalconAdapter

命名空间：`VisionEngine.Extend`

职责：HALCON 算法桥接预留接口。

说明：当前通过反射检测 `HalconDotNet` 是否加载，避免公共视觉引擎强绑定现场 HALCON SDK。

### 8.2 ThreeDPointCloudParser

职责：3D 深度图和 XYZ 文本点云解析预留接口。

能力：

- 深度图转点云
- XYZ 文本点云解析
- 预留 3D 相机厂商 SDK 接入点


# VisionEngine 部署使用手册

## 1. 目录规范

视觉引擎固定路径：

```text
D:\work\VisionPLC Fusion\Code\CommonCore\VisionEngine
```

关键目录：

| 目录 | 用途 |
| --- | --- |
| `SimResource` | OK/NG 测试图集 |
| `Models/Onnx` | 主 ONNX 模型 |
| `BackupModel` | 备用模型 |
| `Cache/ImageSave` | 检测图片缓存和落盘输出 |
| `Log` | 验证日志和运行日志 |
| `CameraDriver` | 相机厂商驱动文件预留 |

## 2. 前置资源要求

### 2.1 OK/NG 测试图集

建议目录结构：

```text
CommonCore/VisionEngine/SimResource
├── OK
│   ├── ok_001.jpg
│   └── ok_002.jpg
└── NG
    ├── ng_001.jpg
    └── ng_002.jpg
```

支持格式：

- `.bmp`
- `.jpg`
- `.jpeg`
- `.png`

当前检查结果：

- `SimResource` 目录存在
- 目录内未发现图片文件
- 因缺少测试图集，无法完成真实 UI 自动循环播放观察

### 2.2 ONNX 模型

建议目录结构：

```text
CommonCore/VisionEngine/Models/Onnx
└── defect.onnx

CommonCore/VisionEngine/BackupModel
└── defect_backup.onnx
```

当前检查结果：

- `Models/Onnx` 目录存在
- 目录内未发现 `.onnx` 模型文件
- 因缺少模型，无法完成真实 YOLO 推理和运行中模型替换观察

## 3. 编译命令

模块独立编译：

```powershell
dotnet build CommonCore/VisionEngine -c Release
```

最近执行结果：

```text
已成功生成。
0 个警告
0 个错误
```

三版本发布：

```powershell
dotnet publish CommonCore/VisionEngine -c Release -p:DefineConstants=LIGHT_VERSION -o ./Output/Demo_Light
dotnet publish CommonCore/VisionEngine -c Release -p:DefineConstants=STANDARD_VERSION -o ./Output/Demo_Standard
dotnet publish CommonCore/VisionEngine -c Release -p:DefineConstants=HIGHEND_VERSION -o ./Output/Demo_HighEnd
```

## 4. WPF 主程序试运行步骤

WPF 主程序路径：

```text
Solution/Demos/Demo_HighEnd/src/VisionPLC.DemoHighEnd.Wpf
```

启动命令：

```powershell
dotnet run --project "Solution/Demos/Demo_HighEnd/src/VisionPLC.DemoHighEnd.Wpf/VisionPLC.DemoHighEnd.Wpf.csproj" -c Release
```

预期界面：

- 4K 大屏可视化页面
- 多设备集中监控页面
- IoT 与 Web 报表 Tab
- 报警与故障仿真页面

当前限制：

- WPF 项目尚未接入 `VisionEngine` 项目引用
- 界面尚未直接加载 `SimResource` 图集
- 界面尚未提供 YOLO 置信度滑块
- 界面尚未绑定 `ModelHotLoader`

## 5. 置信度滑块验证标准

目标操作：

1. 启动 WPF 主程序。
2. 加载 OK/NG 图集。
3. 进入视觉检测页面。
4. 拖动置信度滑块。
5. 观察低置信度缺陷框是否实时隐藏，高置信度缺陷框是否保留。

验收标准：

- 滑块数值变化后，不需要重启程序。
- 标注图在 1 秒内刷新。
- 低于阈值的检测框隐藏。
- 高于阈值的检测框显示。
- 良率、NG 数量、当前检测结果同步刷新。

当前状态：

- 底层 `YoloInferOptions.ConfidenceThreshold` 已支持阈值过滤。
- `OnnxRuntimeInfer` 已支持缺陷框和类别置信度绘制。
- WPF UI 尚未提供绑定控件，不能进行界面实测。

## 6. 模型热重载验证标准

目标操作：

1. 启动 WPF 主程序。
2. 确认主模型位于 `Models/Onnx`。
3. 程序运行中替换 `.onnx` 文件。
4. 观察模型自动重载日志。
5. 观察后续推理结果变化。

验收标准：

- 替换模型时程序不退出。
- `ModelReloaded` 事件触发。
- 旧 Runtime Session 被释放。
- 新 Runtime Session 创建成功。
- 主模型损坏时自动加载 `BackupModel` 备用模型。
- UI 显示模型更新时间、模型路径和加载状态。

当前状态：

- 底层 `ModelHotLoader` 已实现文件监听、MD5 校验、备用模型降级。
- `Models/Onnx` 目录当前没有模型文件。
- WPF UI 尚未绑定模型热重载状态，不能进行界面实测。

## 7. 日志查看

命令：

```powershell
Get-Content D:\work\VisionPLC Fusion\Code\CommonCore\VisionEngine\Log\VerifyResult.log
```

当前日志用于记录：

- 编译结果
- 资源检查结果
- UI 验证阻塞项
- 后续接入建议

## 8. HighEnd WPF 接入 VisionEngine 建议

需要在 `VisionPLC.DemoHighEnd.Wpf.csproj` 中增加：

```xml
<ProjectReference Include="..\..\..\..\..\CommonCore\VisionEngine\VisionEngine.csproj" />
```

需要新增或改造 UI：

- 视觉检测 Tab
- 相机画面区域绑定 `CameraFrame`
- 置信度 Slider 绑定 `YoloInferOptions.ConfidenceThreshold`
- 模型状态栏绑定 `ModelHotLoader.LastLoadResult`
- 标注图显示区域绑定 `OnnxRuntimeInfer.DrawDetections`
- 图集自动循环播放按钮绑定 `VirtualCameraDevice`

需要新增运行时服务：

- `VisionEngineRuntimeService`
- `VisionInferenceViewModel`
- `VisionImageDisplayAdapter`

## 9. 完工判定

可判定为 VisionEngine 模块级完成的条件：

- `dotnet build CommonCore/VisionEngine -c Release` 通过，0 警告 0 错误。
- 三版本 `publish` 全部通过。
- 虚拟相机循环读取测试通过。
- YOLO 推理与绘图测试通过。
- 模型热重载测试通过。
- 多相机同步压力测试通过。

可判定为 HighEnd WPF 界面联调完成的条件：

- WPF 项目引用 `VisionEngine`。
- `SimResource` 内 OK/NG 图集可自动循环播放。
- 置信度 Slider 能实时控制标注显示。
- 替换 `Models/Onnx` 模型时 UI 不重启且推理结果同步更新。
- `VerifyResult.log` 记录完整通过结论。


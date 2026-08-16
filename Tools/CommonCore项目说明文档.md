# CommonCore 项目说明文档

项目路径：`D:\work\VisionPLC Fusion\Code\src\VisionPLC.CommonCore`
测试路径：`D:\work\VisionPLC Fusion\Code\tests\VisionPLC.CommonCore.Tests`
目标框架：`.NET 8`

## 1. 定位

`VisionPLC.CommonCore` 是 VisionPLC-Fusion-Demo 的公共底层类库，服务于 `Demo_Light`、`Demo_Standard`、`Demo_HighEnd` 三套分支。

该类库只提供通用驱动接口、仿真基类、工具封装、配置模型和基础实现，不写入具体客户产线业务逻辑，避免业务硬编码和跨层循环依赖。

## 2. 目录结构

```text
VisionPLC.CommonCore
├── Drivers
│   ├── PlcDriver                 # Modbus TCP / S7 PLC 驱动接口与仿真实现
│   ├── VisionCaptureDriver       # 真实/虚拟相机采集接口
│   └── IoTDriver                 # OPC UA / MQTT 预留接口
├── VisionEngine
│   ├── ImagePreprocessing        # 图像预处理扩展目录
│   ├── OnnxYolo                  # ONNX YOLO 推理扩展目录
│   ├── VirtualCameraSimulation   # 虚拟相机仿真扩展目录
│   └── OcrAndMeasurement         # OCR / 尺寸测量扩展目录
├── DataStorage
│   ├── MySQL                     # MySQL 封装目录
│   ├── Backup                    # 数据库备份扩展目录
│   └── Transactions              # 事务工具扩展目录
├── BusinessCommon
│   ├── Permission                # 权限校验扩展目录
│   ├── Audit                     # 操作审计扩展目录
│   ├── Alarm                     # 报警基础类扩展目录
│   └── Recipe                    # 配方通用逻辑扩展目录
└── Tools
    ├── Logging                   # log4net 封装扩展目录
    ├── ExcelExport               # EPPlus 导出扩展目录
    ├── Chart                     # ScottPlot 数据工具扩展目录
    ├── FaultSimulation           # 故障仿真基类扩展目录
    ├── Watchdog                  # 看门狗监控扩展目录
    └── OfflineNuGet              # 离线 NuGet 工具扩展目录
```

## 3. 已实现能力

| 模块 | 已实现内容 |
| --- | --- |
| PlcDriver | `IPlcDriver`、Modbus TCP/S7 协议枚举、点位模型、内存 PLC 仿真驱动 |
| VisionCaptureDriver | `IVisionCaptureDriver`、图像帧模型、虚拟相机循环采集 |
| IoTDriver | OPC UA/MQTT 预留枚举、IoT 发布接口、空实现 |
| VisionEngine | 图像预处理接口、YOLO 模型配置、推理结果模型、仿真 YOLO 引擎、OCR/尺寸测量接口 |
| DataStorage | MySQL 执行器、MySQL 备份参数生成、事务工具 |
| BusinessCommon | 三级权限、操作审计、报警基础类、配方选择器 |
| Tools | log4net 日志封装、EPPlus Excel 导出、ScottPlot 图表数据工具、故障仿真基类、看门狗、离线 NuGet 命令生成 |

## 4. NuGet 依赖

| 依赖 | 用途 |
| --- | --- |
| HslCommunication | PLC / Modbus TCP / S7 通信适配 |
| Emgu.CV | 图像预处理和视觉扩展 |
| Microsoft.ML.OnnxRuntime | ONNX YOLO 推理 |
| MySqlConnector | MySQL 生产数据库访问 |
| ScottPlot | 图表数据与 UI 渲染扩展 |
| EPPlus | Excel 报表导出 |
| log4net | 日志封装 |

## 5. 解耦约束

| 约束 | 说明 |
| --- | --- |
| CommonCore 不引用 UI | WinForms/WPF 只能在 App 层使用 |
| CommonCore 不写具体产线业务 | 只保留通用接口、基类、模型和工具 |
| 业务层依赖接口 | Business 应通过 `IPlcDriver`、`IVisionInferenceEngine`、`IDatabaseExecutor` 等接口调用 |
| 驱动层不调用业务层 | PLC、相机、IoT 驱动只负责设备通信 |
| 视觉层不写数据库 | 推理引擎只返回检测结果 |
| 数据层不访问 PLC | 数据封装只负责存储、备份和事务 |

## 6. 单元测试

测试项目：

```text
tests\VisionPLC.CommonCore.Tests
```

已覆盖：

| 测试 | 覆盖内容 |
| --- | --- |
| `PlcDriverTests` | 内存 PLC 来料信号读取、OK/NG 结果回写 |
| `VisionEngineTests` | 仿真 YOLO 推理、虚拟相机循环读取 |
| `DataStorageTests` | MySQL 连接工厂、备份参数、基础建表/插入/查询 |

MySQL 基础建表/插入/查询测试默认读取环境变量 `VISIONPLC_MYSQL_TEST_CONNECTION`。未配置本机 MySQL 测试库时，该用例只跳过真实数据库访问，避免开发环境被外部服务阻塞。

执行命令：

```powershell
dotnet test "D:\work\VisionPLC Fusion\Code\VisionPLC.Fusion.sln" --configuration Release
```

## 7. 后续扩展建议

| 阶段 | 建议 |
| --- | --- |
| Demo_Light | 使用 `InMemoryPlcDriver`、`VirtualCameraDriver`、`SimulatedYoloInferenceEngine` 完成闭环 |
| Demo_Standard | 替换为真实 Modbus TCP 驱动、MySQL 仓储、标准报警与权限 |
| Demo_HighEnd | 增加多相机、多工位、WPF 图表、MES 断点续传、MySQL 高可用部署 |

## 8. 当前验证结果

已执行：

```powershell
dotnet build "D:\work\VisionPLC Fusion\Code\VisionPLC.Fusion.sln" --configuration Release
dotnet test "D:\work\VisionPLC Fusion\Code\VisionPLC.Fusion.sln" --configuration Release --no-build
```

结果：编译通过，单元测试通过。

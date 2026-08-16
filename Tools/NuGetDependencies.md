﻿﻿﻿﻿﻿﻿﻿﻿﻿# VisionPLC Fusion NuGet 依赖清单

| 分类 | 包名 | 用途 | 备注 |
| --- | --- | --- | --- |
| PLC 通信 | HslCommunication | Modbus TCP / Siemens S7 通信适配 | CommonCore 驱动层引用 |
| 视觉处理 | Emgu.CV | 图像预处理、尺寸测量扩展 | 视觉算法层引用 |
| AI 推理 | Microsoft.ML.OnnxRuntime | YOLO ONNX 模型推理 | 视觉算法层引用 |
| 生产数据库 | MySqlConnector | MySQL 生产数据、报警、账号、配方访问 | 作为唯一数据库驱动 |
| 图表 | ScottPlot | 趋势图、产能图、良率图数据支持 | UI 层渲染扩展 |
| 报表 | EPPlus | Excel 生产报表导出 | 需遵守 EPPlus 授权配置 |
| 日志 | log4net | 系统日志、报警日志封装 | CommonCore 工具层引用 |

离线导出脚本：`D:\work\VisionPLC Fusion\Code\Tools\ExportOfflineNuGet.ps1`


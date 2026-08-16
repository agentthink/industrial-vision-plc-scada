# Demo_HighEnd PLC 驱动版本适配说明

## 版本定位

Demo_HighEnd 是 WPF MVVM 高端版，PLC 通信逻辑完整复用 Demo_Standard 的 `StandardPlcCommunicationService`，底层直接引用 CommonCore PlcDriver，不重复实现驱动代码。

## 项目引用

- 已引用 `Demo_Standard\src\VisionPLC.DemoStandard.Core\VisionPLC.DemoStandard.Core.csproj`。
- 已引用 `src\VisionPLC.CommonCore\VisionPLC.CommonCore.csproj`。
- 项目编译常量：`DEMO_HIGHEND`。
- PLC 复用入口：`ViewModels\MainViewModel.cs` 中的 `StandardPlcCommunicationService`。

## 启用功能

| 功能 | 状态 |
| --- | --- |
| Demo_Standard PLC 通信适配服务 | 完整复用 |
| `ModbusTcpDriver` | 启用 |
| `S7Driver` / Siemens S7-1200/1500 | 启用 |
| `PlcStationManager` 多站点容器 | 启用 |
| 心跳重连、断网缓存、持久化补发 | 启用 |
| 多 PLC 站点配置模型 | 启用 |

## 预留功能

| 功能 | 状态 |
| --- | --- |
| OPC UA PLC 数据转发 | 仅接口和占位类预留 |
| MQTT PLC 数据转发 | 仅接口和占位类预留 |
| WPF 物联网配置 Tab | UI 占位已预留 |
| IoT ServerUrl / NodeId / Broker / Topic 配置 | 后续二次开发接入 |

## 预留代码位置

- `src\VisionPLC.DemoHighEnd.Wpf\Services\HighEndPlcTelemetryForwarders.cs`
- `src\VisionPLC.DemoHighEnd.Wpf\MainWindow.xaml`
- `src\VisionPLC.DemoHighEnd.Wpf\ViewModels\MainViewModel.cs`

## 版本隔离规则

HighEnd 只在上层 WPF UI 增加 IoT 占位与高端可视化页面，PLC 通信底层不分叉，统一复用 Standard/Core/CommonCore 的实现，后续 OPC UA/MQTT 只作为数据转发扩展入口接入。

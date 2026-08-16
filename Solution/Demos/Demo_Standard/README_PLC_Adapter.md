# Demo_Standard PLC 驱动版本适配说明

## 版本定位

Demo_Standard 是商用标准版 WinForms 项目，完整启用 CommonCore PlcDriver 模块能力，包括 Modbus TCP、Siemens S7、多 PLC 站点、心跳重连、断网缓存和持久化补发。

## 项目引用

- `VisionPLC.DemoStandard.Core` 已引用 `src\VisionPLC.CommonCore\VisionPLC.CommonCore.csproj`。
- `VisionPLC.DemoStandard.WinForms` 通过 Core 复用 PLC 通信适配服务。
- 项目编译常量：`DEMO_STANDARD`。
- PLC 适配入口：`src\VisionPLC.DemoStandard.Core\StandardPlcCommunicationService.cs`。

## 启用功能

| 功能 | 状态 |
| --- | --- |
| `ModbusTcpDriver` | 启用 |
| `S7Driver` / Siemens S7-1200/1500 | 启用 |
| `PlcStationManager` 多站点容器 | 启用 |
| 多站点 IP、端口、站号、寄存器偏移配置 | 启用 |
| 3 秒心跳重连底层能力 | 启用 |
| `PlcPendingWriteCache` 断网缓存 | 启用 |
| JSONL 本地持久化补发 | 启用 |
| 缓存容量、批次、溢出策略配置 | 启用 |
| 补发日志查看 | 启用 |

## UI 展示

WinForms 主界面包含 `PLC通信配置` 页签，展示：

- 协议选择与多站点 IP 配置。
- Modbus TCP + S7 双协议站点列表。
- 缓存容量、持久化文件、待补发数量。
- 站点注册和补发相关运行日志。

## 版本隔离规则

Standard 版本通过 `StandardPlcCommunicationService` 统一接入 CommonCore 的 `PlcStationManager` 和缓存配置。Light 版本不引用该服务，因此不会从低配版本调用多站点或 S7 能力。

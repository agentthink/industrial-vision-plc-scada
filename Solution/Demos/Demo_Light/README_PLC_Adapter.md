# Demo_Light PLC 驱动版本适配说明

## 版本定位

Demo_Light 是轻量化 WinForms 单机演示版本，仅保留单 PLC、单 Modbus TCP 虚拟链路，用于笔记本零硬件闭环演示。

## 项目引用

- 已引用 `src\VisionPLC.CommonCore\VisionPLC.CommonCore.csproj`。
- 项目编译常量：`DEMO_LIGHT`。
- PLC 创建入口：`src\VisionPLC.DemoLight.WinForms\Services\LightPlcDriverFactory.cs`。

## 启用功能

| 功能 | 状态 |
| --- | --- |
| CommonCore PlcDriver 抽象接口 | 启用 |
| `ModbusTcpDriver` 虚拟驱动 | 启用 |
| 单 PLC 连接配置 | 启用 |
| Modbus TCP 协议 | 锁定启用 |
| 虚拟 PLC 来料、急停、结果回写闭环 | 启用 |

## 禁用功能

| 功能 | 状态 |
| --- | --- |
| Siemens S7-1200/1500 协议选项 | 禁用 |
| `S7Driver` 上层入口 | 禁用 |
| `PlcStationManager` 多站点配置入口 | 禁用 |
| 多 PLC IP/端口/偏移配置页面 | 移除 |
| 断网缓存参数页面和补发日志页面 | 不开放 |

## 版本隔离规则

Light 版本只通过 `LightPlcDriverFactory.CreateSingleVirtualModbusDriver()` 创建 PLC 驱动。该工厂在 `DEMO_LIGHT` 编译常量下返回单个 `ModbusTcpDriver`，业务层不直接创建 S7 驱动，也不调用多站点容器。

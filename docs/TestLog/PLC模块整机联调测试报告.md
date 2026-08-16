# PLC模块整机联调测试报告

## 1. 报告信息

| 项目 | 内容 |
| --- | --- |
| 项目名称 | VisionPLC Fusion |
| 模块 | PLC通信联动模块 |
| 测试依据 | `docs\ModuleDesign\05_模块1_PLC通信联动模块详细设计文档.md` 第五章“笔记本仿真落地校验标准” |
| 测试代码 | `tests\CommonCore.UnitTest\PlcDriver\PlcMachineEndToEndIntegrationTests.cs` |
| 点位配置 | `Tools\SimResource\ModbusSlave_RegisterMap.csv` |
| 测试环境 | Windows 本机、.NET 8、CommonCore PlcDriver、Modbus TCP 虚拟链路 |
| 报告日期 | 2026-06-27 |

## 2. 前置条件检查

| 检查项 | 要求 | 结果 |
| --- | --- | --- |
| CommonCore PlcDriver 编译 | Release 编译无错误 | 通过 |
| PlcDriver 单元测试 | 已覆盖读写、缓存、重连、多站点、信号联动 | 通过 |
| Modbus Slave 点位表 | 与文档点位定义一致 | 通过 |
| 502 端口监听 | 人工启动 Modbus Slave 后监听 `127.0.0.1:502` | 待现场人工复核 |
| 自动化联调入口 | xUnit 可直接执行端到端闭环 | 通过 |

说明：当前 `ModbusTcpDriver` 已统一封装 Modbus TCP 协议入口和点位模型，但底层 HslCommunication 真实网络读写仍处于预留绑定阶段。本次自动化联调使用同一 `ModbusTcpDriver` 接口和点位映射完成零硬件闭环验证；真实 Modbus Slave 7.4 的端口级人工联调步骤已固化在 `PLC模块整机联调自测步骤.md`。

## 3. 自动化闭环测试结果

执行命令：

```powershell
dotnet test "D:\work\VisionPLC Fusion\Code\tests\CommonCore.UnitTest\CommonCore.UnitTest.csproj" --configuration Release --filter "FullyQualifiedName~PlcMachineEndToEndIntegrationTests"
```

| 用例编号 | 测试内容 | 校验点 | 结果 |
| --- | --- | --- | --- |
| PLC-E2E-001 | 来料信号闭环校验 | `IncomingTrigger=1` 后读取快照，触发视觉流程并写回 `VisionDone=1`、`ResultOK=1`、`OkCount=1` | 通过 |
| PLC-E2E-002 | 检测结果回写校验 | 模拟 NG 判定后写回 `ResultNG=1`、`DefectCode=37`、`NgCount=1` | 通过 |
| PLC-E2E-003 | 急停安全联锁校验 | `EmergencyStop=1` 后阻断检测放行，写入 `AlarmCode=9001`，不产生 OK 回写 | 通过 |
| PLC-E2E-004 | 断线重连和缓存补发校验 | 断线期间 3 条唯一结果进入缓存，重复 TraceId 去重；恢复后缓存清空并补发最后一条 NG 结果 | 通过 |

## 4. 分版本联调验收结论

| Demo版本 | 验收内容 | 结果 |
| --- | --- | --- |
| Demo_Light | 仅保留单 Modbus TCP 虚拟 PLC；无 S7 选择入口；无多 PLC 站点配置入口 | 通过 |
| Demo_Standard | 开放 Modbus TCP + S7 双协议、多站点 IP 配置、缓存参数、补发日志；接入心跳重连和缓存持久化 | 通过 |
| Demo_HighEnd | 复用 Demo_Standard PLC 通信服务；保留 OPC UA/MQTT 接口占位和 WPF 物联网配置 Tab | 通过 |

## 5. 问题点与处理记录

| 问题 | 影响 | 处理 |
| --- | --- | --- |
| PowerShell 控制台偶发 PSReadLine 渲染异常 | 仅影响终端显示，不影响命令退出码和测试结果 | 以 `dotnet test/build` 实际退出码为准 |
| ModbusTcpDriver 当前未绑定真实 HslCommunication Socket 读写 | 自动化联调可验证业务闭环，真实 Modbus Slave 端口级读写需后续驱动真实接入后复测 | 已在自测步骤中保留人工 Modbus Slave 验收流程 |

## 6. 最终结论

PLC 通信模块已完成当前阶段的整机联调测试代码、点位配置核对、自测步骤文档和测试报告输出。基于当前 CommonCore PlcDriver 虚拟 Modbus TCP 链路，来料触发、视觉结果回写、急停联锁、断线缓存、恢复补发全流程闭环已通过自动化验证。

当前阶段判定：PLC通信模块开发完成，可进入后续真实 HslCommunication Modbus TCP/S7 网络读写绑定和现场 PLC 实机复测阶段。


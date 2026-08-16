# PLC通信模块分阶段试运行自测操作手册

## 1. 文档目的

本文档用于指导开发、测试和交付人员按照“底层驱动先行、上层界面后验收”的顺序，对 VisionPLC Fusion 项目的 PLC 通信模块进行分阶段试运行自测。

依据文档：

- `docs/ModuleDesign/05_模块1_PLC通信联动模块详细设计文档.md`
- `Tools/SimResource/ModbusSlave_RegisterMap.csv`
- `docs/TestLog/PLC模块整机联调自测步骤.md`
- `docs/TestLog/PLC模块整机联调测试报告.md`

项目根目录：

```powershell
D:\work\VisionPLC Fusion\Code
```

必须严格按以下顺序执行：

1. 阶段1：运行 `CommonCore.UnitTest` 单元测试项目，验证底层 PLC 驱动能力。
2. 阶段2：启动 `Demo_Standard` 商用标准版，验证完整可视化闭环。
3. 阶段3：启动 `Demo_Light` 轻量化演示版，验证低配版本功能裁剪。
4. 阶段4：启动 `Demo_HighEnd` WPF 高端拓展版，验证高端界面和预留入口。

重要界面边界：

- 阶段1是单元测试，仅显示控制台或测试工具窗口，不会弹出工控上位机主界面。
- 阶段2、阶段3、阶段4是 Demo 程序试运行，会弹出对应版本的可视化上位机界面。

## 2. 前置环境

### 2.1 基础软件

| 项目 | 要求 |
| --- | --- |
| 操作系统 | Windows 10/11 x64 |
| 运行权限 | 管理员权限 |
| .NET | .NET 8 SDK，包含 WinForms/WPF 桌面组件 |
| 仿真工具 | Modbus Slave 7.4 |
| 默认端口 | Modbus TCP 监听 `502` |
| 项目根目录 | `D:\work\VisionPLC Fusion\Code` |

### 2.2 Modbus Slave 点位配置

人工界面联调前，必须先启动 Modbus Slave，并按 `Tools/SimResource/ModbusSlave_RegisterMap.csv` 创建点位。

关键点位如下：

| 地址 | 点位名 | 类型 | 用途 |
| --- | --- | --- | --- |
| `00001` | `IncomingTrigger` | Coil | 来料触发 |
| `00002` | `VisionBusy` | Coil | 视觉检测忙碌 |
| `00003` | `VisionDone` | Coil | 视觉检测完成 |
| `00004` | `ResultOK` | Coil | OK 回写 |
| `00005` | `ResultNG` | Coil | NG 回写 |
| `00006` | `EmergencyStop` | Coil | 急停输入 |
| `00007` | `FaultReset` | Coil | 故障复位 |
| `00008` | `Heartbeat` | Coil | 上位机心跳 |
| `40001` | `PartId` | UInt16 | 工件编号 |
| `40003` | `DefectCode` | UInt16 | 缺陷代码 |
| `40004` | `AlarmCode` | UInt16 | 报警代码 |
| `40005` | `CycleTimeMs` | UInt16 | 检测节拍 |
| `40006` | `OkCount` | UInt16 | OK 累计 |
| `40007` | `NgCount` | UInt16 | NG 累计 |

Modbus Slave 校验要求：

- 监听地址：`127.0.0.1`
- 监听端口：`502`
- 协议：Modbus TCP
- 站号：默认 `1`
- `IncomingTrigger`、`EmergencyStop`、`ResultOK`、`ResultNG` 等 Coil 点位可人工置位和复位。
- `DefectCode`、`AlarmCode`、`CycleTimeMs`、`OkCount`、`NgCount` 等寄存器可人工观察数值变化。

## 3. 阶段1：运行 CommonCore 单元测试项目

### 3.1 阶段目标

阶段1用于验证 PLC 通信模块底层能力是否合格，包括：

- 单 PLC 线圈和寄存器单条读写。
- 多点批量读取。
- 3 秒心跳断线重连。
- 断网缓存补发。
- 缓存去重和容量溢出策略。
- 多 PLC 并发通信和点位隔离。
- 来料信号、急停信号联动回调。
- 整机端到端虚拟闭环流程。

### 3.2 界面说明

单元测试仅在控制台、`dotnet test` 输出窗口或 IDE 测试资源管理器中显示执行结果。

本阶段不会弹出工控上位机主界面，不会显示相机画面、设备状态面板、PLC 配置页面、故障仿真面板。

如执行阶段1时弹出了 WinForms/WPF 主界面，说明启动目标错误，应立即停止并检查命令是否误运行了 Demo 项目。

### 3.3 执行命令

在管理员 PowerShell 中执行：

```powershell
cd "D:\work\VisionPLC Fusion\Code"
dotnet test ".\tests\CommonCore.UnitTest\CommonCore.UnitTest.csproj" --configuration Release
```

只运行 PLC 驱动相关用例：

```powershell
dotnet test ".\tests\CommonCore.UnitTest\CommonCore.UnitTest.csproj" --configuration Release --filter "FullyQualifiedName~PlcDriver"
```

只运行整机端到端联调用例：

```powershell
dotnet test ".\tests\CommonCore.UnitTest\CommonCore.UnitTest.csproj" --configuration Release --filter "FullyQualifiedName~PlcMachineEndToEndIntegrationTests"
```

### 3.4 必须通过的用例清单

| 用例编号 | 用例名称 | 校验点 |
| --- | --- | --- |
| `PLC-RW-001` | 单 PLC 线圈和寄存器支持单条读写 | `ReadBoolAsync`、`WriteBoolAsync`、`ReadUInt16Async`、`WriteUInt16Async` 正常 |
| `PLC-RW-002` | 单 PLC 支持多点批量读取 | `ReadBatchAsync` 可一次读取多个点位 |
| `PLC-OFF-001` | 离线检测结果进入断网缓存并按 TraceId 去重 | 离线写入入缓存，重复 `TraceId` 不重复入队 |
| `PLC-OFF-002` | 缓存容量溢出按停线策略抛出异常 | 达到容量上限后触发停线策略 |
| `PLC-OFF-003` | 断线后自动重连并补发缓存检测结果 | 恢复在线后按时序补发 |
| `PLC-MULTI-001` | 多 PLC 站点可并发通信且点位相互隔离 | 多站点并发读写互不污染 |
| `PLC-MULTI-002` | 多站点名称索引和 TryGet 读取稳定 | 站点注册、查询、读取稳定 |
| `PLC-LINK-001` | 来料信号上升沿触发拍照检测回调 | `IncomingTrigger` 触发业务回调 |
| `PLC-LINK-002` | 急停信号触发联锁回调并写入报警码 | `EmergencyStop` 触发停机和报警码 |
| `PLC-LINK-003` | 虚拟 PLC 复位后清除来料、急停和结果回写点位 | 复位后关键点位清零 |
| `PLC-E2E-001` | Modbus 来料信号触发视觉流程并完成 OK 结果回写 | 来料、拍照、OK 回写闭环 |
| `PLC-E2E-002` | Modbus 视觉 NG 判定结果可回写缺陷编码 | NG、缺陷码、NG 计数回写 |
| `PLC-E2E-003` | 急停置位后检测流程停机并写入报警码 | 急停后禁止 OK 放行 |
| `PLC-E2E-004` | 断线期间检测结果入缓存并在重连后按时序补发 | 无重复、无丢失、补发后清空缓存 |

### 3.5 阶段1合格标准

必须同时满足：

- `dotnet test` 退出码为 `0`。
- PLC 驱动相关用例全部 `Passed`。
- 失败数为 `0`。
- 未出现编译错误。
- 未出现缓存文件无法写入、路径权限不足、测试超时等异常。

只有阶段1全部通过，才允许进入阶段2启动可视化 Demo。

### 3.6 阶段1失败定位方法

| 现象 | 排查路径 |
| --- | --- |
| 编译失败 | 执行 `dotnet build .\VisionPLC.Fusion.sln --configuration Release`，先修复 CommonCore 或测试项目编译错误 |
| 单点读写失败 | 检查 `src/VisionPLC.CommonCore/Drivers/PlcDriver` 下点位名是否与测试用例一致 |
| 批量读取失败 | 检查 `ReadBatchAsync` 是否遗漏点位或类型转换异常 |
| 断线重连失败 | 检查 `ReconnectIntervalMilliseconds`、`HeartbeatIntervalMilliseconds` 和驱动状态是否进入 `Offline` 后恢复 `Online` |
| 缓存补发失败 | 检查 `Data/PlcCache` 或测试临时 JSONL 文件是否有写权限 |
| 多站点并发失败 | 检查站点名称是否重复，点位字典是否被多个站点共享写入 |
| 来料回调失败 | 检查 `IncomingTrigger` 是否形成上升沿，测试探针是否收到回调 |
| 急停联锁失败 | 检查 `EmergencyStop` 置位后是否阻断检测流程，并写入 `AlarmCode` |

## 4. 阶段2：启动 Demo_Standard 商用标准版

### 4.1 阶段目标

阶段2用于验证商用标准版完整 PLC 通信能力和可视化闭环流程。

Demo_Standard 应完整启用：

- Modbus TCP 协议。
- Siemens S7-1200/1500 协议。
- 多 PLC 站点管理。
- 3 秒心跳断线重连。
- 断网缓存、JSONL 持久化、恢复补发。
- PLC 通信配置页面。
- 多站点管理 Tab。
- 设备状态面板。
- 故障仿真面板。

### 4.2 界面说明

启动 Demo_Standard 后，程序应完整弹出 WinForms 商用标准版主界面。

界面应可见：

- PLC 通信配置页面。
- Modbus TCP/S7 协议选择控件。
- 多站点管理 Tab。
- 站点 IP、端口、站号、寄存器偏移配置区域。
- 连接状态三色指示灯。
- 设备状态面板。
- 相机画面区域。
- 产量统计和良率显示。
- 报警管理或红色报警提示区域。
- 故障仿真面板。
- 缓存参数、待补发数量、补发日志相关区域。

### 4.3 前置要求

1. 以管理员权限启动 Modbus Slave。
2. 导入或人工创建 `Tools/SimResource/ModbusSlave_RegisterMap.csv` 中的标准寄存器点位。
3. 确认 Modbus Slave 监听 `127.0.0.1:502`。
4. 确认本机 502 端口未被其他程序占用。
5. 阶段1单元测试已全部通过。

端口检查命令：

```powershell
netstat -ano | findstr ":502"
```

### 4.4 启动命令

```powershell
cd "D:\work\VisionPLC Fusion\Code"
dotnet run --project ".\Solution\Demos\Demo_Standard\src\VisionPLC.DemoStandard.WinForms\VisionPLC.DemoStandard.WinForms.csproj" --configuration Release
```

### 4.5 完整闭环界面校验流程

#### 4.5.1 PLC 连接界面校验

操作步骤：

1. 打开 Demo_Standard 主界面。
2. 进入 PLC 通信配置页面。
3. 在协议下拉框选择 `Modbus TCP`。
4. 配置站点：
   - IP：`127.0.0.1`
   - 端口：`502`
   - 站号：`1`
   - 点位配置：使用标准寄存器表。
5. 点击连接。
6. 新增第二个站点，用于验证多站点配置入口存在。
7. 切换协议下拉框，确认可选择 `Siemens S7`。

界面预期：

- 连接中显示黄色或等待状态。
- 连接成功显示绿色在线状态。
- 断开或失败显示红色离线状态。
- 多站点列表可新增、选择、删除或查看站点。
- Modbus TCP 和 S7 协议均可在界面选择。

合格标准：

- 协议可切换。
- 多站点可新增。
- 状态灯能随连接状态实时变化。
- 无界面卡死、异常弹窗或未处理异常。

#### 4.5.2 来料信号闭环校验

操作步骤：

1. 保持 Demo_Standard 与 Modbus Slave 连接在线。
2. 在 Modbus Slave 中将 `00001 IncomingTrigger` 从 `0` 改为 `1`。
3. 如需区分工件，可将 `40001 PartId` 改为 `1001` 或其他编号。
4. 观察 Demo_Standard 主界面。

界面预期：

- 上位机轮询读取到来料信号。
- 相机画面区域自动刷新或显示一次检测动作。
- 产量统计区域开始变化。
- 当前工件编号或检测记录刷新。

合格标准：

- `IncomingTrigger=1` 后界面有明确响应。
- 未触发急停时，检测流程能够进入拍照/检测状态。
- 无需人工点击检测按钮即可形成来料触发闭环。

#### 4.5.3 OK/NG 检测结果回写校验

操作步骤：

1. 通过界面或仿真流程触发一次 OK 检测。
2. 观察 Modbus Slave 中：
   - `00004 ResultOK`
   - `00005 ResultNG`
   - `40003 DefectCode`
   - `40005 CycleTimeMs`
   - `40006 OkCount`
3. 再触发一次 NG 检测。
4. 观察 Modbus Slave 中：
   - `00004 ResultOK`
   - `00005 ResultNG`
   - `40003 DefectCode`
   - `40007 NgCount`

界面预期：

- OK 时良率上升或 OK 计数增加。
- NG 时 NG 计数增加，缺陷记录刷新。
- 界面检测记录列表出现本次结果。

PLC 点位预期：

- OK 结果：`ResultOK=1`，`ResultNG=0`，`DefectCode=0`。
- NG 结果：`ResultOK=0`，`ResultNG=1`，`DefectCode` 为非 0 缺陷编码。
- `CycleTimeMs` 写入本次检测节拍。
- `OkCount` 或 `NgCount` 对应累计变化。

合格标准：

- UI 良率和 PLC 回写点位一致。
- OK/NG 不允许同时为 `1`。
- 缺陷编码写回准确。

#### 4.5.4 急停安全联锁校验

操作步骤：

1. 保持程序在线。
2. 在 Modbus Slave 中将 `00006 EmergencyStop` 从 `0` 改为 `1`。
3. 保持 `IncomingTrigger=1`，模拟急停期间仍有来料。
4. 观察 Demo_Standard 界面。

界面预期：

- 弹出红色置顶报警弹窗或明显红色报警提示。
- 设备状态灯变红。
- 检测流程暂停。
- 相机拍照、推理和 OK 放行动作被阻断。
- 日志区域记录急停报警。

PLC 点位预期：

- `40004 AlarmCode` 写入急停报警码。
- `ResultOK` 不允许被置为 `1`。
- `VisionBusy` 应停止或复位。

合格标准：

- 急停信号置位后立即联锁停机。
- 不产生 OK 放行。
- UI 有明确报警提示。
- 日志有急停记录。

#### 4.5.5 断线重连和缓存补发校验

操作步骤：

1. 保持 Demo_Standard 与 Modbus Slave 在线。
2. 手动停止 Modbus Slave，或关闭监听端口，模拟断网。
3. 在 Demo_Standard 中连续触发多条检测结果。
4. 观察界面是否显示离线标识和待补发数量。
5. 重新启动 Modbus Slave，并恢复 `127.0.0.1:502` 监听。
6. 等待自动重连。
7. 观察补发提示、补发日志和 Modbus Slave 点位。

界面预期：

- 断开后连接状态变红或显示离线。
- 断线期间检测结果进入缓存。
- 待补发数量增加。
- 恢复连接后状态变绿。
- 界面弹出缓存补发完成提示或补发日志追加完成记录。

合格标准：

- 断线期间不丢失检测结果。
- 恢复后按产生顺序补发。
- 重复 TraceId 不重复补发。
- 补发完成后待补发数量清零。
- 无界面卡死或未处理异常。

## 5. 阶段3：启动 Demo_Light 轻量化演示版

### 5.1 阶段目标

阶段3用于验证轻量化版本是否只保留单 Modbus 虚拟 PLC 闭环能力，并正确裁剪高级功能。

Demo_Light 应保留：

- 单 PLC 连接配置。
- Modbus TCP 虚拟 PLC。
- 来料触发。
- OK/NG 回写。
- 急停报警。
- 简易产量统计。

Demo_Light 必须禁用或隐藏：

- S7 协议选择下拉框。
- 多站点配置 Tab。
- 多 PLC IP/端口/偏移配置页面。
- OPC UA/MQTT 配置入口。
- 缓存补发高级参数页面。

### 5.2 界面说明

启动 Demo_Light 后，程序应弹出轻量化简化上位机界面。

界面应可见：

- 单 Modbus 虚拟 PLC 配置区域。
- 相机画面区域。
- 简易产量统计。
- 检测记录列表。
- 仿真操作面板。

界面不应可见：

- 多站点配置 Tab。
- S7 协议选择下拉框。
- 多 PLC 管理页面。
- 物联网配置 Tab。
- 高级缓存补发配置页面。

### 5.3 启动命令

```powershell
cd "D:\work\VisionPLC Fusion\Code"
dotnet run --project ".\Solution\Demos\Demo_Light\src\VisionPLC.DemoLight.WinForms\VisionPLC.DemoLight.WinForms.csproj" --configuration Release
```

### 5.4 校验流程

操作步骤：

1. 启动 Demo_Light。
2. 检查主界面是否为简化上位机界面。
3. 检查 PLC 配置区域是否只允许单 Modbus 虚拟 PLC。
4. 触发一次来料信号或点击仿真来料。
5. 触发一次 OK 检测和一次 NG 检测。
6. 触发急停。
7. 检查是否存在 S7、多站点、OPC UA/MQTT 等高级入口。

界面预期：

- 来料后相机画面和产量统计刷新。
- OK/NG 结果能在检测记录和统计区域体现。
- 急停后出现报警提示，检测暂停。
- 找不到 S7 协议选择入口。
- 找不到多站点配置入口。

合格标准：

- 单 Modbus 虚拟 PLC 闭环正常。
- 基础来料、OK/NG 回写、急停报警正常。
- 不出现低配版本禁用功能入口。
- 界面无异常弹窗和卡死。

## 6. 阶段4：启动 Demo_HighEnd WPF 高端拓展版

### 6.1 阶段目标

阶段4用于验证高端 WPF 版本是否完整复用标准版 PLC 通信能力，同时正常加载高端可视化和物联网预留界面。

Demo_HighEnd 应具备：

- WPF MVVM 4K 大屏可视化主界面。
- PLC 通信配置区。
- 与 Demo_Standard 一致的 PLC 联动效果。
- OPC UA 配置 Tab。
- MQTT 配置 Tab。
- 物联网预留接口占位，无编译异常、无界面加载异常。

### 6.2 界面说明

启动 Demo_HighEnd 后，程序应弹出 WPF 高端拓展版主界面。

界面应可见：

- 4K 大屏数据可视化区域。
- PLC 通信配置区。
- 多设备或多站点状态展示区域。
- PLC 状态、检测结果、报警状态联动展示。
- 物联网 OPC UA/MQTT 配置 Tab。

注意：

- OPC UA/MQTT 当前仅为 UI 框架和接口预留。
- 本阶段只验证页面可正常加载、按钮和配置区无异常，不要求完成真实 OPC UA/MQTT 通信。

### 6.3 启动命令

```powershell
cd "D:\work\VisionPLC Fusion\Code"
dotnet run --project ".\Solution\Demos\Demo_HighEnd\src\VisionPLC.DemoHighEnd.Wpf\VisionPLC.DemoHighEnd.Wpf.csproj" --configuration Release
```

### 6.4 校验流程

操作步骤：

1. 启动 Demo_HighEnd。
2. 检查 WPF 主界面是否完整加载。
3. 进入 PLC 通信配置区。
4. 按 Demo_Standard 的 Modbus TCP 流程连接本地 Modbus Slave。
5. 触发来料、OK/NG、急停、断线恢复流程。
6. 打开 OPC UA/MQTT 物联网配置 Tab。
7. 点击或切换预留配置项，确认无异常。

界面预期：

- WPF 主界面完整展示。
- PLC 连接、状态刷新、检测结果联动效果与 Demo_Standard 一致。
- 急停后界面显示报警状态。
- OPC UA/MQTT Tab 正常加载。
- 预留功能提示清晰，不发生未实现异常。

合格标准：

- PLC 闭环能力与标准版一致。
- 高端界面加载正常。
- 物联网预留页面无报错。
- 编译和运行无异常。

## 7. 高频问题快速排查清单

### 7.1 Modbus Slave 连接失败

现象：

- Demo_Standard 或 Demo_HighEnd 连接状态一直为红色。
- 提示连接失败、超时或无法访问端口。

排查步骤：

1. 确认 Modbus Slave 已启动并监听 `502`。
2. 执行端口检查：

```powershell
netstat -ano | findstr ":502"
```

3. 确认 Demo 中 IP 为 `127.0.0.1`，端口为 `502`。
4. 确认以管理员权限运行，避免 502 低端口权限问题。
5. 检查 Windows 防火墙是否拦截本地监听。
6. 检查是否有其他程序占用 502 端口。

合格修复结果：

- Modbus Slave 正常监听。
- Demo 状态灯由红色转为绿色。

### 7.2 界面无来料信号刷新

现象：

- `IncomingTrigger` 已置位，但相机画面、产量统计无变化。

排查步骤：

1. 确认修改的是 `00001 IncomingTrigger`。
2. 确认点位类型是 Coil，不是 Holding Register。
3. 确认 Demo 当前连接的站点就是本地 Modbus Slave。
4. 检查是否处于急停状态，`00006 EmergencyStop` 必须为 `0`。
5. 检查界面是否处于暂停、停机或报警未复位状态。
6. 查看运行日志中是否有轮询异常。

合格修复结果：

- `IncomingTrigger=1` 后界面触发检测流程。
- 相机画面或检测记录刷新。

### 7.3 检测 OK/NG 后 PLC 点位未回写

现象：

- UI 显示检测完成，但 Modbus Slave 中 `ResultOK`、`ResultNG`、`DefectCode` 未变化。

排查步骤：

1. 确认连接状态为在线。
2. 确认未处于急停状态。
3. 检查 `ResultOK=00004`、`ResultNG=00005`、`DefectCode=40003` 点位是否创建正确。
4. 检查是否写到了错误站点或错误寄存器区。
5. 查看日志中是否出现通信超时或写入失败。
6. 运行阶段1 `PLC-E2E-001`、`PLC-E2E-002` 定位底层写回能力。

合格修复结果：

- OK 时 `ResultOK=1`、`ResultNG=0`。
- NG 时 `ResultOK=0`、`ResultNG=1`，`DefectCode` 为非 0。

### 7.4 急停后界面没有报警

现象：

- `EmergencyStop` 已置位，但界面没有红色报警，检测仍继续。

排查步骤：

1. 确认修改的是 `00006 EmergencyStop`。
2. 确认 PLC 连接在线。
3. 确认界面没有连接到其他站点。
4. 检查报警模块是否被隐藏或日志面板是否有异常。
5. 运行阶段1 `PLC-LINK-002` 和 `PLC-E2E-003` 定位底层急停联锁。

合格修复结果：

- 急停置位后设备状态变红。
- 检测流程暂停。
- 不允许 OK 放行。
- `AlarmCode` 写入急停报警码。

### 7.5 缓存补发界面无提示

现象：

- 断网后恢复连接，但界面没有补发完成提示。

排查步骤：

1. 确认断网期间确实产生了检测结果。
2. 检查待补发数量是否大于 `0`。
3. 检查缓存文件路径是否可写，默认位于 `Data/PlcCache` 或站点配置对应 JSONL 文件。
4. 检查恢复连接后状态灯是否变绿。
5. 等待一个重连周期，默认按 3 秒心跳和重连策略判断。
6. 查看补发日志是否记录成功但提示弹窗被关闭。
7. 运行阶段1 `PLC-OFF-003` 和 `PLC-E2E-004` 验证底层补发能力。

合格修复结果：

- 待补发数量恢复为 `0`。
- 补发日志记录成功。
- PLC 端最终点位与最后一条检测结果一致。

### 7.6 低配版本界面出现禁用功能入口

现象：

- Demo_Light 中出现 S7 协议下拉框、多站点 Tab、OPC UA/MQTT 页面或高级缓存补发参数。

排查步骤：

1. 确认启动的是 Demo_Light 项目：

```powershell
.\Solution\Demos\Demo_Light\src\VisionPLC.DemoLight.WinForms\VisionPLC.DemoLight.WinForms.csproj
```

2. 检查项目编译常量是否包含 `DEMO_LIGHT`。
3. 检查界面是否误复用了 Standard 的 PLC 配置控件。
4. 检查是否误引用 `StandardPlcCommunicationService` 或多站点容器入口。
5. 对照 `Solution/Demos/Demo_Light/README_PLC_Adapter.md` 修正启用和禁用功能。

合格修复结果：

- Demo_Light 仅保留单 Modbus 虚拟 PLC。
- 无 S7、多站点、OPC UA/MQTT、高级缓存参数入口。

### 7.7 HighEnd 物联网 Tab 加载异常

现象：

- Demo_HighEnd 启动后 OPC UA/MQTT Tab 报错或界面空白。

排查步骤：

1. 执行 HighEnd 项目编译：

```powershell
dotnet build ".\Solution\Demos\Demo_HighEnd\src\VisionPLC.DemoHighEnd.Wpf\VisionPLC.DemoHighEnd.Wpf.csproj" --configuration Release
```

2. 检查 `HighEndPlcTelemetryForwarders.cs` 是否存在。
3. 检查 `MainWindow.xaml` 和 `MainViewModel.cs` 绑定是否正常。
4. 确认 OPC UA/MQTT 当前只做预留，不应要求真实服务连接成功。

合格修复结果：

- 物联网 Tab 正常显示。
- 预留按钮和配置区可切换。
- 不出现未处理异常。

## 8. 完工验收标准

PLC 通信模块只有在以下条件全部满足后，才能判定开发闭环完成。

| 验收项 | 标准 | 结论填写 |
| --- | --- | --- |
| CommonCore 单元测试 | `CommonCore.UnitTest` 全量通过，PLC 驱动用例全部 `Pass` | 通过 / 不通过 |
| 底层驱动能力 | 单寄存器读写、批量读写、心跳重连、缓存补发、多站点并发、来料/急停回调均正常 | 通过 / 不通过 |
| Demo_Standard | 可视化主界面完整显示，PLC 配置、多站点、设备状态、故障仿真页面可见 | 通过 / 不通过 |
| 标准版闭环流程 | 来料、拍照、OK/NG、结果回写、急停、断线重连、缓存补发全部无异常 | 通过 / 不通过 |
| Demo_Light | 轻量化界面正常，单 Modbus 虚拟 PLC 闭环可用 | 通过 / 不通过 |
| Light 裁剪 | 无 S7、无多站点、无 OPC UA/MQTT、无高级缓存参数入口 | 通过 / 不通过 |
| Demo_HighEnd | WPF 高端界面正常加载，PLC 联动效果与标准版一致 | 通过 / 不通过 |
| HighEnd 预留接口 | OPC UA/MQTT 预留 Tab 正常加载，无编译异常、无运行异常 | 通过 / 不通过 |
| 联调记录 | `docs/TestLog/PLC模块整机联调测试报告.md` 已记录结果和问题点 | 通过 / 不通过 |

最终结论：

- 全部验收项通过：本 PLC 通信模块开发闭环完成，可进入下一阶段视觉模块开发。
- 任一验收项不通过：不得进入下一模块开发，必须先按本手册故障排查清单修复并复测。

## 9. 推荐验收记录格式

每次试运行完成后，建议在联调报告或验收记录中填写：

```text
试运行日期：
执行人员：
机器编号：
Modbus Slave 版本：
.NET SDK 版本：
阶段1 CommonCore.UnitTest 结果：
阶段2 Demo_Standard 界面闭环结果：
阶段3 Demo_Light 裁剪结果：
阶段4 Demo_HighEnd 预留界面结果：
发现问题：
处理结果：
最终结论：
```

## 10. 注意事项

- 不允许跳过阶段1直接验收 Demo 界面。
- 不允许用 Demo_Light 的通过结果替代 Demo_Standard 的完整闭环验收。
- 不允许将 OPC UA/MQTT 真实通信能力作为当前 HighEnd 阶段必验项，当前只验收预留界面和接口占位。
- 不允许在 Light 版本中暴露 S7、多站点和物联网入口。
- 若控制台出现 PowerShell 显示渲染异常，应以 `dotnet build`、`dotnet test` 的退出码和测试统计为准。

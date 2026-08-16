# VisionPLC Fusion 工业视觉 PLC-MES 上位机系统

VisionPLC Fusion 是一套面向工业产线的视觉检测、PLC 通讯、MES 对接、数据追溯和离线演示一体化上位机系统。项目以 `.NET 8` 为主技术栈，提供 `Demo_Light`、`Demo_Standard`、`Demo_HighEnd` 三套版本，覆盖从轻量化售前演示到标准工控部署、再到高端可视化看板扩展的完整使用场景。

## 技术支持

| 联系方式 | 账号 |
| --- | --- |
| 微信 | `15169190211` |
| QQ | `714221161` |

项目根目录：

```text
D:\work\VisionPLC Fusion\Code
```

离线部署包目录：

```text
ReleaseOffPackage/
```

新版展示截图目录：

```text
docs/Snapshots/
```

---

## 项目背景与工厂痛点

在典型自动化产线中，视觉检测、PLC 控制、MES 数据上报和设备稳定性工具往往由不同系统分别实现，现场集成成本高、排障链路长，售前演示也依赖真实硬件环境。VisionPLC Fusion 针对这些痛点进行模块化整合，重点解决以下问题：

| 工厂痛点 | 系统解决方式 |
| --- | --- |
| 视觉检测与 PLC 信号链路割裂 | 提供虚拟 PLC、虚拟相机、AI 检测闭环流程，模拟来料、检测、OK/NG 判定与联锁动作 |
| 设备异常无法快速演示 | 内置 FaultSim 故障仿真面板，可一键触发 PLC 断线、相机离线、磁盘满、模型损坏、急停等场景 |
| 数据追溯链路不完整 | 打通检测记录、缺陷分类、报警日志、操作审计、MES 上报与报表统计 |
| 售前演示依赖真实硬件 | 提供离线仿真资源、测试图集、仿真模型和自包含部署包，笔记本即可跑通演示 |
| 现场部署环境复杂 | 提供环境自检、离线 NuGet 导出、单文件自包含发布包和离线部署工具 |
| 长时间运行稳定性不足 | 提供 WatchDog 看门狗、DiskMonitor 磁盘监控、分级日志和异常联动保护 |

---

## 功能截图

> 以下图片来自 `docs/Snapshots`，已按应用窗口区域重新截图，适合 Gitee README 直接展示。

### 登录权限界面

![登录权限界面](docs/Snapshots/1.登录权限界面.png)

### PLC 虚拟通信仿真

![PLC虚拟通信仿真](docs/Snapshots/2.PLC虚拟通信仿真.png)

### AI 视觉检测 OK/NG 识别

![AI视觉检测OKNG识别](docs/Snapshots/3.AI视觉检测OKNG识别.png)

### 良率报表柏拉图

![良率报表柏拉图](docs/Snapshots/4.良率报表柏拉图.png)

### MES 仿真对接界面

![MES仿真对接界面](docs/Snapshots/5.MES仿真对接界面.png)

### FaultSim 故障仿真面板

![FaultSim故障仿真面板](docs/Snapshots/6.FaultSim故障仿真面板.png)

### 磁盘监控与分级日志界面

![磁盘监控与分级日志界面](docs/Snapshots/7.磁盘监控&分级日志界面.png)

### 看门狗进程运行界面

![看门狗进程运行界面](docs/Snapshots/8.看门狗进程运行界面.png)

### HighEnd 版 Web 远程看板

![HighEnd版Web远程看板](docs/Snapshots/9.HighEnd版Web远程看板.png)

### 离线部署工具界面

![离线部署工具界面](docs/Snapshots/10.离线部署工具界面.png)

---

## 五大核心模块

### 1. PLC 通讯与仿真模块

PLC 通讯模块位于 `CommonCore/Drivers/PlcDriver` 和 Demo 工程中，负责设备侧通讯、仿真信号、断线保护和缓存补发。

核心能力：

- 支持 Modbus TCP 通讯演示。
- 标准版和高端版预留 Siemens S7-1200/1500 通讯能力。
- 提供统一 PLC 抽象接口，上层业务不直接操作底层寄存器。
- 支持多 PLC 工位配置、站点 IP、端口和寄存器偏移配置。
- 支持 3 秒心跳检测、通讯失败日志、自动重连和断线缓存补发。
- Light 版本保留单 Modbus 虚拟 PLC，适合快速演示。

### 2. AI 视觉检测模块

视觉模块位于 `CommonCore/VisionEngine`，用于模拟工业相机采图、图像预处理、AI 推理、模型管理和 NG 图归档。

核心能力：

- 虚拟相机循环读取 OK/NG 测试图集。
- 图像预处理、AI 缺陷检测、OK/NG 判定和置信度展示。
- ONNX 模型热加载、MD5 完整性校验和备用模型回退。
- 异步图片写入队列，避免主检测流程被磁盘 IO 阻塞。
- Standard 版本扩展 OCR、尺寸测量、缺陷分类和图像归档。
- HighEnd 版本预留 HALCON、3D 点云、OPC UA/MQTT 数据转发接口。

### 3. UI 权限、报警与审计模块

UI 权限报警模块覆盖 WinForms 标准界面、Light 精简界面和 HighEnd WPF 大屏界面。

核心能力：

- Demo_Standard 支持 `operator`、`technician`、`admin` 三类账号切换。
- 操作工、技术员、管理员分级权限控制，越权功能自动禁用或拦截。
- 分级报警体系：提示预警、设备故障、紧急联锁停机。
- 报警触发、恢复、历史记录、全年报警导出。
- 操作审计日志记录操作人、时间、参数变化和来源模块。
- HighEnd 提供大屏可视化、远程看板和高级扩展展示入口。

### 4. DataStorage 数据存储、报表与 MES 模块

DataStorage 模块位于 `DataStorage`，负责数据库访问、报表统计、MES 对接和版本功能边界控制。

核心能力：

- DBCore 统一封装数据库访问接口。
- 支持 SQLite/MySQL 切换设计，项目测试环境优先使用 MySQL。
- 生产检测记录、缺陷分类、设备报警、操作审计、工艺配方等表结构设计。
- 良率曲线、缺陷饼图、缺陷柱状图、品管柏拉图。
- Excel 报表导出和定时导出能力。
- MES HTTP JSON 上报、断网缓存、恢复后补发。
- HighEnd 版本提供轻量 Web 报表看板展示。

### 5. ToolsCommon 稳定性与离线部署工具集

ToolsCommon 位于 `ToolsCommon`，包含 WatchDog、DiskMonitor、LogManage、FaultSim 和 DeployTools 五类工具。

核心能力：

- WatchDog 独立外部进程守护主程序，主程序关闭或心跳超时后自动拉起。
- DiskMonitor 实时监控磁盘剩余容量，低容量时预警并阻断 NG 图片写入。
- LogManage 基于分级日志体系输出 Info、Warning、Error 日志。
- FaultSim 可视化触发 PLC 断线、相机离线、磁盘满、模型损坏、产线急停。
- DeployTools 提供环境自检、离线 NuGet 导出和一键离线打包脚本。

---

## 三版本功能差异对照表

| 功能项 | Demo_Light 精简版 | Demo_Standard 标准版 | Demo_HighEnd 高端版 |
| --- | --- | --- | --- |
| 目标场景 | 快速演示、轻量部署 | 标准商用演示、完整业务闭环 | 高端大屏、远程看板、扩展能力展示 |
| UI 框架 | WinForms 精简界面 | WinForms 完整业务界面 | WPF 高端可视化界面 |
| 登录权限 | 固定操作工 `suxiaolan` | `operator`、`technician`、`admin` | 与 Standard 一致 |
| RBAC 权限控制 | 关闭 | 启用 | 启用 |
| 操作审计 | 精简 | 完整 | 完整 |
| PLC 协议 | 单 Modbus 虚拟 PLC | Modbus TCP、S7 多协议设计 | 复用 Standard，预留 OPC UA/MQTT |
| 多 PLC 工位 | 不启用 | 启用 | 启用 |
| 断线缓存补发 | 精简 | 完整 | 完整 |
| 虚拟相机 | 启用 | 启用 | 启用 |
| AI OK/NG 检测 | 基础检测 | 完整检测、缺陷分类 | 完整检测、高端扩展 |
| OCR/尺寸测量 | 不启用 | 启用 | 启用 |
| HALCON/3D 接口 | 不启用 | 不启用或预留 | 预留/展示 |
| 报警管理 | 基础报警 | 分级报警、恢复、导出 | 分级报警、大屏展示 |
| MES 对接 | 不启用 | 启用 | 启用 |
| 报表统计 | 基础良率 | 良率、缺陷、柏拉图、导出 | 报表 + Web 看板 |
| WatchDog | 可配套使用 | 推荐配套使用 | 可配套使用 |
| FaultSim | 可配套演示 | 推荐配套演示 | 可配套演示 |
| 离线部署包 | 已生成 | 已生成 | 已生成 |

---

## 整体技术栈

| 类别 | 技术 |
| --- | --- |
| 开发框架 | .NET 8 |
| UI | WinForms、WPF |
| 语言 | C#、PowerShell、BAT |
| PLC 通讯 | HslCommunication、Modbus TCP、Siemens S7 设计 |
| 视觉处理 | OpenCvSharp4、SixLabors.ImageSharp 2.1.10 |
| AI 推理 | ONNX Runtime 设计、YOLO 缺陷检测流程 |
| 数据库 | MySQL、SQLite 兼容设计、EF Core |
| 报表导出 | NPOI、Excel |
| 日志 | log4net 风格分级日志设计 |
| 部署 | dotnet publish、win-x64、自包含、单文件发布 |
| 测试 | xUnit、系统测试用例、离线仿真验收 |
| 运行环境 | Windows 10/11 x64，建议 16GB 以上内存 |

---

## 离线仿真演示方案

本项目支持无真实 PLC、无真实相机、无真实 MES 的笔记本离线闭环演示。

推荐演示顺序：

1. 启动 `Demo_Standard` 主程序。
2. 使用 `operator` 登录，进入实时检测页签。
3. 启动虚拟 PLC 与虚拟相机仿真。
4. 执行一次多 PLC + 视觉检测闭环，查看 OK/NG 判定。
5. 切换 `technician`，演示报警恢复、配方保存、MES 上报。
6. 启动 FaultSim，触发 PLC 通信断线、相机离线、磁盘空间满溢、模型损坏和急停。
7. 启动 DataStorage WPF，查看生产记录、良率报表、缺陷统计和 MES 数据。
8. 启动 WatchDog，关闭主程序后观察自动守护拉起能力。
9. 启动 Demo_HighEnd，展示大屏可视化和远程看板扩展能力。

离线演示资源：

| 资源 | 位置 |
| --- | --- |
| 离线部署包 | `ReleaseOffPackage/` |
| 测试图集 | `ReleaseOffPackage/<版本>/Resources/SimResource` |
| 仿真模型 | `ReleaseOffPackage/<版本>/Resources/Models` |
| 环境自检工具 | `ReleaseOffPackage/<版本>/Tools/DeployTools/EnvCheck.bat` |
| 离线 NuGet 脚本 | `ReleaseOffPackage/<版本>/Tools/DeployTools/ExportOfflineNuGet.ps1` |
| 故障仿真工具 | `ReleaseOffPackage/<版本>/Tools/FaultSim/ToolsCommon.FaultSim.WinForms.exe` |
| 看门狗工具 | `ReleaseOffPackage/<版本>/Tools/WatchDog/ToolsCommon.WatchDog.exe` |
| 数据报表工具 | `ReleaseOffPackage/<版本>/Tools/DataStorage/DataStorage.Wpf.exe` |

---

## 部署运行步骤

### 1. 获取离线包

进入目录：

```text
ReleaseOffPackage/
```

可直接使用以下 ZIP 包：

| 版本 | ZIP 包 |
| --- | --- |
| Demo_Light | `ReleaseOffPackage/Demo_Light_Offline_win-x64.zip` |
| Demo_Standard | `ReleaseOffPackage/Demo_Standard_Offline_win-x64.zip` |
| Demo_HighEnd | `ReleaseOffPackage/Demo_HighEnd_Offline_win-x64.zip` |

### 2. 解压并运行

推荐优先运行标准版：

```text
ReleaseOffPackage/Demo_Standard/VisionPLC.DemoStandard.WinForms.exe
```

其他版本入口：

```text
ReleaseOffPackage/Demo_Light/VisionPLC.DemoLight.WinForms.exe
ReleaseOffPackage/Demo_HighEnd/VisionPLC.DemoHighEnd.Wpf.exe
```

### 3. 标准版账号

| 账号 | 角色 | 说明 |
| --- | --- | --- |
| `operator` | 操作工 | 实时检测、基础查看 |
| `technician` | 技术员 | 报警恢复、配方、MES、故障演示 |
| `admin` | 管理员 | 全功能、备份、清理、导出 |

切换用户时，需要先选择账号，再点击 `登录`。

### 4. 配套工具入口

以 `Demo_Standard` 为例：

```text
ReleaseOffPackage/Demo_Standard/Tools/FaultSim/ToolsCommon.FaultSim.WinForms.exe
ReleaseOffPackage/Demo_Standard/Tools/WatchDog/ToolsCommon.WatchDog.exe
ReleaseOffPackage/Demo_Standard/Tools/DataStorage/DataStorage.Wpf.exe
ReleaseOffPackage/Demo_Standard/Tools/DeployTools/EnvCheck.bat
ReleaseOffPackage/Demo_Standard/Tools/DeployTools/BuildOfflinePackage.ps1
```

### 5. 环境要求

- Windows 10/11 x64。
- 建议 16GB 以上内存。
- 建议 20GB 以上剩余磁盘空间。
- 部署和运行建议使用管理员权限。
- 如需数据库联调，请准备 MySQL 测试库和连接字符串。

---

## 测试验收标准

项目验收围绕自动化测试、离线仿真、版本差异、稳定性和部署完整性进行。

| 验收项 | 标准 |
| --- | --- |
| 编译打包 | 三版本均可 Release win-x64 自包含单文件发布 |
| 主程序启动 | Demo_Light、Demo_Standard、Demo_HighEnd 均可正常启动，无闪退 |
| 登录权限 | Standard/HighEnd 支持三账号切换，Light 固定操作工 |
| PLC 仿真 | 虚拟 PLC 点位联动、来料触发、断线重连、缓存补发流程可演示 |
| 视觉检测 | 虚拟相机读取图集，AI 输出 OK/NG 判定和缺陷信息 |
| 数据追溯 | 检测记录、缺陷、报警、操作记录可查询 |
| 报表展示 | 良率、缺陷统计、柏拉图和导出功能可演示 |
| MES 对接 | 标准 JSON 上报、断网缓存、恢复补发可演示 |
| 故障仿真 | PLC 断线、相机离线、磁盘满、模型损坏、急停均可触发和恢复 |
| 稳定性 | WatchDog 能监控主程序，异常关闭后执行守护逻辑 |
| 离线部署 | ZIP 包内包含主程序、工具、模型、图集、文档和环境脚本 |
| 截图文档 | README 和说明书引用截图路径有效，适合 Gitee 展示 |

系统测试文档位置：

```text
docs/10_系统全套测试用例/
```

软件使用说明书位置：

```text
docs/11_软件使用说明书/VisionPLC_Fusion_软件使用说明书.md
```

---

## 仓库目录说明

```text
VisionPLC Fusion/Code
├─ CommonCore/                         # 通用核心模块、PLC 驱动、VisionEngine 资源
├─ DataStorage/                        # 数据存储、报表、MES、版本功能控制
├─ docs/                               # 项目文档、测试用例、说明书、展示截图
│  ├─ 10_系统全套测试用例/             # 系统测试方案与测试用例
│  ├─ 11_软件使用说明书/               # 软件使用说明书和内嵌截图
│  └─ Snapshots/                       # README 展示截图
├─ Module3_UIAuthAlarm/                # UI 权限、报警、审计独立模块
├─ ReleaseOffPackage/                  # 三版本离线部署包和 ZIP
│  ├─ Demo_Light/                      # 精简版离线包
│  ├─ Demo_Standard/                   # 标准版离线包
│  ├─ Demo_HighEnd/                    # 高端版离线包
│  ├─ Demo_Light_Offline_win-x64.zip
│  ├─ Demo_Standard_Offline_win-x64.zip
│  └─ Demo_HighEnd_Offline_win-x64.zip
├─ SimResource/                        # 仿真资源目录
├─ Solution/Demos/                     # 三套 Demo 源码工程
│  ├─ Demo_Light/
│  ├─ Demo_Standard/
│  └─ Demo_HighEnd/
├─ src/                                # 主工程公共源码
├─ SystemTest/                         # 系统测试项目与测试用例生成工具
├─ tests/                              # 单元测试和集成测试
├─ Tools/                              # 环境检查、部署脚本、辅助工具
├─ ToolsCommon/                        # WatchDog、DiskMonitor、LogManage、FaultSim、DeployTools
├─ VisionPLC.Fusion.sln                # 根解决方案
└─ README.md                           # 项目说明文档
```

---

## 截图引用路径清单

| 序号 | 截图 | 相对路径 |
| --- | --- | --- |
| 1 | 登录权限界面 | `docs/Snapshots/1.登录权限界面.png` |
| 2 | PLC 虚拟通信仿真 | `docs/Snapshots/2.PLC虚拟通信仿真.png` |
| 3 | AI 视觉检测 OK/NG 识别 | `docs/Snapshots/3.AI视觉检测OKNG识别.png` |
| 4 | 良率报表柏拉图 | `docs/Snapshots/4.良率报表柏拉图.png` |
| 5 | MES 仿真对接界面 | `docs/Snapshots/5.MES仿真对接界面.png` |
| 6 | FaultSim 故障仿真面板 | `docs/Snapshots/6.FaultSim故障仿真面板.png` |
| 7 | 磁盘监控与分级日志界面 | `docs/Snapshots/7.磁盘监控&分级日志界面.png` |
| 8 | 看门狗进程运行界面 | `docs/Snapshots/8.看门狗进程运行界面.png` |
| 9 | HighEnd 版 Web 远程看板 | `docs/Snapshots/9.HighEnd版Web远程看板.png` |
| 10 | 离线部署工具界面 | `docs/Snapshots/10.离线部署工具界面.png` |

---

## 当前交付状态

- 三版本源码已整理。
- 三版本离线部署包已生成。
- 三版本 ZIP 离线包已生成。
- README 展示截图已重新按窗口区域截取。
- 软件使用说明书已更新到 `V1.3`。
- 离线包内已同步说明书、截图、模型、测试图集、数据库设计文档和部署工具。

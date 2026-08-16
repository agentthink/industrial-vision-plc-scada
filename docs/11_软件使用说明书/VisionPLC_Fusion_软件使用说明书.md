# VisionPLC Fusion 业务流使用说明书

版本：V1.3  
适用场景：离线演示、售前演示、现场部署前操作培训  
推荐主演示版本：`Demo_Standard`

## 1. 快速入口

如果你只想马上打开软件，请启动标准版：

`D:\work\VisionPLC Fusion\Code\ReleaseOffPackage\Demo_Standard\VisionPLC.DemoStandard.WinForms.exe`

标准版有完整业务流：用户切换、PLC 仿真、视觉检测、报警、MES、报表、故障仿真。

| 版本/工具 | 适用场景 | exe 位置 |
| --- | --- | --- |
| Demo_Light | 轻量版，固定操作工，基础检测演示 | `D:\work\VisionPLC Fusion\Code\ReleaseOffPackage\Demo_Light\VisionPLC.DemoLight.WinForms.exe` |
| Demo_Standard | 标准版，完整业务流，推荐主演示 | `D:\work\VisionPLC Fusion\Code\ReleaseOffPackage\Demo_Standard\VisionPLC.DemoStandard.WinForms.exe` |
| Demo_HighEnd | 高端版，WPF 大屏和高级扩展演示 | `D:\work\VisionPLC Fusion\Code\ReleaseOffPackage\Demo_HighEnd\VisionPLC.DemoHighEnd.Wpf.exe` |
| FaultSim | 故障仿真面板 | `D:\work\VisionPLC Fusion\Code\ReleaseOffPackage\Demo_Standard\Tools\FaultSim\ToolsCommon.FaultSim.WinForms.exe` |
| DataStorage WPF | 数据、报表、MES 查看 | `D:\work\VisionPLC Fusion\Code\ReleaseOffPackage\Demo_Standard\Tools\DataStorage\DataStorage.Wpf.exe` |
| WatchDog | 看门狗守护程序 | `D:\work\VisionPLC Fusion\Code\ReleaseOffPackage\Demo_Standard\Tools\WatchDog\ToolsCommon.WatchDog.exe` |

## 2. 三个版本的用户和角色

### 2.1 Demo_Light 用户

启动位置：

`D:\work\VisionPLC Fusion\Code\ReleaseOffPackage\Demo_Light\VisionPLC.DemoLight.WinForms.exe`

Light 是轻量版，不提供用户切换。

| 当前用户 | 账号 | 角色 | 能做什么 |
| --- | --- | --- | --- |
| 苏晓岚 | `suxiaolan` | 操作工 | 初始化数据库/产线、一键启动虚拟产线、单次触发检测、停止仿真、查看检测记录 |

界面截图：

![Demo Light](assets/Demo_Light.png)

### 2.2 Demo_Standard 用户

启动位置：

`D:\work\VisionPLC Fusion\Code\ReleaseOffPackage\Demo_Standard\VisionPLC.DemoStandard.WinForms.exe`

Standard 是主演示版本，顶部有 `账号` 下拉框和 `登录` 按钮。切换用户时，先选账号，再点 `登录`。

| 账号 | 显示姓名 | 角色 | 适合演示的业务 |
| --- | --- | --- | --- |
| `operator` | 苏晓岚 | 操作工 | 实时检测、启动虚拟 PLC + 虚拟相机仿真、触发基础报警 |
| `technician` | 周明远 | 技术员 | 操作工能力 + 恢复报警、保存配方、MES 上报、启动/停止故障 |
| `admin` | 林启航 | 管理员 | 技术员能力 + 数据库备份计划、图片自动清理、全年报警导出 |

界面截图：

![Demo Standard](assets/Demo_Standard.png)

### 2.3 Demo_HighEnd 用户

启动位置：

`D:\work\VisionPLC Fusion\Code\ReleaseOffPackage\Demo_HighEnd\VisionPLC.DemoHighEnd.Wpf.exe`

HighEnd 是高端大屏版，右上角有 `账号` 下拉框和 `登录` 按钮。账号体系和 Standard 一致。

| 账号 | 显示姓名 | 角色 | 适合演示的业务 |
| --- | --- | --- | --- |
| `operator` | 苏晓岚 | 操作工 | 查看 4K 大屏、产线状态、多相机可视化 |
| `technician` | 周明远 | 技术员 | 刷新看板、查看报警、设备状态演示 |
| `admin` | 林启航 | 管理员 | Web 报表入口、OPC UA/MQTT 预留、3D 视觉预留、远程报警扩展演示 |

界面截图：

![Demo HighEnd](assets/Demo_HighEnd.png)

## 3. 主业务流：Standard 完整演示

这一段是最推荐的操作路线。每一步都写了软件位置，不需要回头查。

### 3.1 启动标准版

1. 打开目录：

   `D:\work\VisionPLC Fusion\Code\ReleaseOffPackage\Demo_Standard`

2. 双击启动：

   `D:\work\VisionPLC Fusion\Code\ReleaseOffPackage\Demo_Standard\VisionPLC.DemoStandard.WinForms.exe`

3. 等待窗口标题显示：

   `VisionPLC Fusion Demo_Standard - 商用 WinForms 标准版`

4. 确认界面上方有 `账号` 下拉框、`登录` 按钮和当前用户显示区。

### 3.2 操作工业务：基础检测

使用软件：

`D:\work\VisionPLC Fusion\Code\ReleaseOffPackage\Demo_Standard\VisionPLC.DemoStandard.WinForms.exe`

使用账号：`operator`  
角色：苏晓岚 / 操作工

操作步骤：

1. 在顶部 `账号` 下拉框选择 `operator`。
2. 点击 `登录`。
3. 确认右侧显示：`当前用户：苏晓岚 / Operator`。
4. 进入 `实时检测` 页签。
5. 点击 `启动虚拟 PLC + 虚拟相机仿真`。
6. 点击 `执行一次多 PLC + 视觉检测闭环`。
7. 观察实时检测列表是否新增检测记录。

预期结果：

- 操作工能执行基础检测。
- 能看到追溯号、OCR/尺寸演示结果、多 PLC 站点信息。
- 操作工不能执行报警恢复、配方保存、MES 上报、备份、清理和导出。

### 3.3 技术员业务：报警恢复、配方、MES、故障

使用软件：

`D:\work\VisionPLC Fusion\Code\ReleaseOffPackage\Demo_Standard\VisionPLC.DemoStandard.WinForms.exe`

使用账号：`technician`  
角色：周明远 / 技术员

切换登录步骤：

1. 在顶部 `账号` 下拉框从 `operator` 改选为 `technician`。
2. 点击 `登录`。
3. 确认右侧显示：`当前用户：周明远 / Technician`。

报警处理步骤：

1. 进入 `报警管理` 页签。
2. 点击 `触发分级报警`。
3. 观察报警列表新增记录。
4. 点击 `恢复报警`。
5. 观察恢复记录写入列表。

配方维护步骤：

1. 进入 `产品配方` 页签。
2. 点击 `保存演示配方`。
3. 观察配方列表刷新。

MES 上报步骤：

1. 进入 `MES配置` 页签。
2. 点击 `执行 MES HTTP 上报演示`。
3. 观察 MES 日志列表。

故障仿真步骤：

1. 进入 `故障仿真` 页签。
2. 点击 `启动相机离线故障`。
3. 观察故障列表。
4. 点击 `停止故障`。

预期结果：

- 技术员能恢复报警。
- 技术员能保存配方。
- 技术员能执行 MES 上报。
- 技术员能启动和停止故障仿真。
- 技术员不能执行管理员专属的备份、图片清理、全年报警导出。

### 3.4 管理员业务：备份、清理、导出

使用软件：

`D:\work\VisionPLC Fusion\Code\ReleaseOffPackage\Demo_Standard\VisionPLC.DemoStandard.WinForms.exe`

使用账号：`admin`  
角色：林启航 / 管理员

切换登录步骤：

1. 在顶部 `账号` 下拉框选择 `admin`。
2. 点击 `登录`。
3. 确认右侧显示：`当前用户：林启航 / Administrator`。

备份计划步骤：

1. 进入 `数据报表` 页签。
2. 点击 `生成双数据库备份计划`。
3. 观察报表列表中出现备份计划信息。

图片清理步骤：

1. 保持在 `数据报表` 页签。
2. 点击 `执行图片自动清理`。
3. 观察清理结果。

全年报警导出步骤：

1. 进入 `报警管理` 页签。
2. 点击 `全年报警导出`。
3. 观察导出提示或报警列表记录。

预期结果：

- 管理员能执行全部功能。
- 管理员是完整演示时最方便使用的账号。

## 4. Light 业务流：轻量版基础检测

使用软件：

`D:\work\VisionPLC Fusion\Code\ReleaseOffPackage\Demo_Light\VisionPLC.DemoLight.WinForms.exe`

当前用户：苏晓岚 / `suxiaolan`  
角色：操作工  
是否能切换用户：不能。

操作步骤：

1. 打开目录：

   `D:\work\VisionPLC Fusion\Code\ReleaseOffPackage\Demo_Light`

2. 双击启动：

   `D:\work\VisionPLC Fusion\Code\ReleaseOffPackage\Demo_Light\VisionPLC.DemoLight.WinForms.exe`

3. 查看右侧文字：`当前操作工：苏晓岚（suxiaolan）`。
4. 点击 `初始化数据库/产线`。
5. 点击 `一键启动虚拟产线`。
6. 点击 `单次触发检测`。
7. 查看下方检测记录列表。
8. 需要停止时，点击 `停止仿真`。

预期结果：

- Light 能完成基础虚拟检测和记录查看。
- Light 没有账号下拉框。
- Light 没有三级权限切换。
- Light 不演示 MES、Web 看板、OCR、3D、S7、多站点等高级功能。

## 5. HighEnd 业务流：高端大屏演示

使用软件：

`D:\work\VisionPLC Fusion\Code\ReleaseOffPackage\Demo_HighEnd\VisionPLC.DemoHighEnd.Wpf.exe`

推荐账号：`admin`  
角色：林启航 / 管理员

操作步骤：

1. 打开目录：

   `D:\work\VisionPLC Fusion\Code\ReleaseOffPackage\Demo_HighEnd`

2. 双击启动：

   `D:\work\VisionPLC Fusion\Code\ReleaseOffPackage\Demo_HighEnd\VisionPLC.DemoHighEnd.Wpf.exe`

3. 在右上角 `账号` 下拉框选择 `admin`。
4. 点击 `登录`。
5. 确认当前用户显示为：`林启航 / Administrator`。
6. 查看 `4K大屏可视化` 页签。
7. 查看多相机同步可视化、产线 3D 模拟预留视图。
8. 查看 Web 报表入口、OPC UA/MQTT、IoT 网关等扩展信息。

也可以按角色演示：

| 账号 | 演示重点 |
| --- | --- |
| `operator` | 大屏查看、产线状态查看 |
| `technician` | 看板刷新、报警/设备状态查看 |
| `admin` | Web 报表、IoT 网关、3D 视觉、远程报警等高端扩展 |

预期结果：

- HighEnd 用于展示高端界面和扩展能力。
- HighEnd 不是主要生产操作入口，完整生产闭环仍建议用 Standard 演示。

## 6. 故障演示业务流：FaultSim

先启动主程序：

`D:\work\VisionPLC Fusion\Code\ReleaseOffPackage\Demo_Standard\VisionPLC.DemoStandard.WinForms.exe`

推荐在主程序中登录：

- 账号：`technician`
- 角色：周明远 / 技术员

再启动 FaultSim：

`D:\work\VisionPLC Fusion\Code\ReleaseOffPackage\Demo_Standard\Tools\FaultSim\ToolsCommon.FaultSim.WinForms.exe`

界面截图：

![FaultSim](assets/FaultSim.png)

操作步骤：

1. 启动 Standard：

   `D:\work\VisionPLC Fusion\Code\ReleaseOffPackage\Demo_Standard\VisionPLC.DemoStandard.WinForms.exe`

2. 在 Standard 顶部账号下拉框选择 `technician`，点击 `登录`。
3. 启动 FaultSim：

   `D:\work\VisionPLC Fusion\Code\ReleaseOffPackage\Demo_Standard\Tools\FaultSim\ToolsCommon.FaultSim.WinForms.exe`

4. 在 FaultSim 中触发 `PLC通信断线`。
5. 回到 Standard，查看报警、故障或实时检测页签。
6. 恢复故障。
7. 继续演示相机离线、磁盘空间满溢、ONNX 模型损坏、产线急停。

预期结果：

- 触发故障后应有报警或日志记录。
- 恢复故障后系统应回到可运行状态。
- 磁盘满溢场景会触发停止 NG 图片写入保护。

## 7. 数据报表业务流：DataStorage WPF

先制造数据，启动 Standard：

`D:\work\VisionPLC Fusion\Code\ReleaseOffPackage\Demo_Standard\VisionPLC.DemoStandard.WinForms.exe`

建议先登录：

- 账号：`operator`
- 角色：苏晓岚 / 操作工

然后启动 DataStorage：

`D:\work\VisionPLC Fusion\Code\ReleaseOffPackage\Demo_Standard\Tools\DataStorage\DataStorage.Wpf.exe`

界面截图：

![DataStorage](assets/DataStorage_Wpf.png)

操作步骤：

1. 启动 Standard：

   `D:\work\VisionPLC Fusion\Code\ReleaseOffPackage\Demo_Standard\VisionPLC.DemoStandard.WinForms.exe`

2. 登录 `operator`。
3. 在 `实时检测` 页签点击 `启动虚拟 PLC + 虚拟相机仿真`。
4. 点击 `执行一次多 PLC + 视觉检测闭环`，制造演示数据。
5. 启动 DataStorage：

   `D:\work\VisionPLC Fusion\Code\ReleaseOffPackage\Demo_Standard\Tools\DataStorage\DataStorage.Wpf.exe`

6. 查看生产数据、SN/批次追溯、报表统计。
7. 执行 Excel 导出。
8. 需要演示 MES 时，先启动本地仿真 MES 服务，再执行 MES 上报。
9. 停止 MES 服务可演示离线缓存，恢复服务后观察补发。

预期结果：

- 能查看生产记录和报表。
- 能演示追溯、导出、MES 上报和缓存补发。

## 8. 看门狗业务流：WatchDog

先启动主程序：

`D:\work\VisionPLC Fusion\Code\ReleaseOffPackage\Demo_Standard\VisionPLC.DemoStandard.WinForms.exe`

再启动 WatchDog：

`D:\work\VisionPLC Fusion\Code\ReleaseOffPackage\Demo_Standard\Tools\WatchDog\ToolsCommon.WatchDog.exe`

操作步骤：

1. 启动 Standard：

   `D:\work\VisionPLC Fusion\Code\ReleaseOffPackage\Demo_Standard\VisionPLC.DemoStandard.WinForms.exe`

2. 启动 WatchDog：

   `D:\work\VisionPLC Fusion\Code\ReleaseOffPackage\Demo_Standard\Tools\WatchDog\ToolsCommon.WatchDog.exe`

3. 保持主程序运行。
4. 模拟主程序关闭或卡死。
5. 观察 WatchDog 是否执行重启或守护逻辑。

说明：

- WatchDog 主要用于稳定性演示或长时间运行测试。
- 普通界面演示不一定需要启动 WatchDog。

## 9. Module3 独立权限模块账号

注意：这一组账号不是 Standard/HighEnd 的账号。  
只有启动 `Module3_UIAuthAlarm` 独立模块时才使用下面的用户名和密码。

| 角色 | 姓名 | 用户名 | 密码 | 说明 |
| --- | --- | --- | --- | --- |
| 操作工 | 苏晓岚 | `suxiaolan` | `Operator@123` | 只读，查看画面、产量、历史记录 |
| 技术员 | 顾承宇 | `guchengyu` | `Technician@123` | 调整视觉/相机参数，故障复位 |
| 管理员 | 程景鸿 | `chengjinghong` | `Admin@123` | 全功能权限 |

容易混淆的地方：

- Demo_Light：固定显示 `suxiaolan`，不能切换。
- Demo_Standard：使用 `operator / technician / admin`，不输入密码。
- Demo_HighEnd：使用 `operator / technician / admin`，不输入密码。
- Module3 独立模块：使用 `suxiaolan / guchengyu / chengjinghong`，需要密码。

## 10. 完整演示脚本

照着下面做即可完成一轮完整演示。

### 10.1 Standard 主流程

1. 启动：

   `D:\work\VisionPLC Fusion\Code\ReleaseOffPackage\Demo_Standard\VisionPLC.DemoStandard.WinForms.exe`

2. 登录 `operator`。
3. 进入 `实时检测`，点击 `启动虚拟 PLC + 虚拟相机仿真`。
4. 点击 `执行一次多 PLC + 视觉检测闭环`。
5. 切换账号为 `technician`，再点 `登录`。
6. 进入 `报警管理`，点击 `触发分级报警`，再点击 `恢复报警`。
7. 进入 `产品配方`，点击 `保存演示配方`。
8. 进入 `MES配置`，点击 `执行 MES HTTP 上报演示`。
9. 切换账号为 `admin`，再点 `登录`。
10. 进入 `数据报表`，点击 `生成双数据库备份计划`。
11. 点击 `执行图片自动清理`。
12. 进入 `报警管理`，点击 `全年报警导出`。

### 10.2 DataStorage 数据展示

1. 启动：

   `D:\work\VisionPLC Fusion\Code\ReleaseOffPackage\Demo_Standard\Tools\DataStorage\DataStorage.Wpf.exe`

2. 查看生产记录、报表和追溯数据。

### 10.3 FaultSim 故障展示

1. 启动：

   `D:\work\VisionPLC Fusion\Code\ReleaseOffPackage\Demo_Standard\Tools\FaultSim\ToolsCommon.FaultSim.WinForms.exe`

2. 在 Standard 中保持 `technician` 或 `admin` 登录。
3. 触发 PLC 断线、相机离线、磁盘满溢、急停。

### 10.4 HighEnd 大屏展示

1. 启动：

   `D:\work\VisionPLC Fusion\Code\ReleaseOffPackage\Demo_HighEnd\VisionPLC.DemoHighEnd.Wpf.exe`

2. 登录 `admin`。
3. 展示 4K 大屏、Web 报表、OPC UA/MQTT、3D 视觉预留。

### 10.5 Light 裁剪版展示

1. 启动：

   `D:\work\VisionPLC Fusion\Code\ReleaseOffPackage\Demo_Light\VisionPLC.DemoLight.WinForms.exe`

2. 说明 Light 固定操作工 `suxiaolan`，没有用户切换。
3. 演示基础检测和记录列表。

## 11. 常见问题

### 11.1 我在 Light 里找不到切换用户

正常。Light 是轻量版，固定操作工 `suxiaolan`，没有用户切换入口。  
要切换用户，请启动：

`D:\work\VisionPLC Fusion\Code\ReleaseOffPackage\Demo_Standard\VisionPLC.DemoStandard.WinForms.exe`

### 11.2 Standard 里怎么切换用户

在 Standard 顶部：

1. 点击 `账号` 下拉框。
2. 选择 `operator`、`technician` 或 `admin`。
3. 再点击 `登录`。

只选择下拉框不会切换成功，必须再点击 `登录`。

### 11.3 我用 suxiaolan 登录 Standard 不成功

Standard 不使用 `suxiaolan` 作为登录账号。  
Standard 使用：

- `operator`
- `technician`
- `admin`

`suxiaolan / guchengyu / chengjinghong` 是 Module3 独立模块账号。

### 11.4 哪个账号最适合完整演示

完整演示最省事用 `admin`。  
权限隔离演示按这个顺序：

`operator → technician → admin`

### 11.5 FaultSim 没反应怎么办

检查：

1. Standard 是否已启动：

   `D:\work\VisionPLC Fusion\Code\ReleaseOffPackage\Demo_Standard\VisionPLC.DemoStandard.WinForms.exe`

2. Standard 是否已登录 `technician` 或 `admin`。
3. FaultSim 是否已启动：

   `D:\work\VisionPLC Fusion\Code\ReleaseOffPackage\Demo_Standard\Tools\FaultSim\ToolsCommon.FaultSim.WinForms.exe`

4. 是否在 Standard 的 `报警管理` 或 `故障仿真` 页签查看结果。

## 12. 截图和报告位置

本说明书内嵌截图目录：

`D:\work\VisionPLC Fusion\Code\docs\11_软件使用说明书\assets`

README 展示用新版截图目录：

`D:\work\VisionPLC Fusion\Code\docs\Snapshots`

新版截图已按窗口区域重新截取，不再包含 Trae CN、命令行或桌面背景。文件清单如下：

| 序号 | 文件名 | 用途 |
| --- | --- | --- |
| 1 | `1.登录权限界面.png` | Standard 登录与账号切换说明 |
| 2 | `2.PLC虚拟通信仿真.png` | PLC 通信配置与虚拟仿真说明 |
| 3 | `3.AI视觉检测OKNG识别.png` | AI 视觉 OK/NG 检测说明 |
| 4 | `4.良率报表柏拉图.png` | 良率报表与柏拉图说明 |
| 5 | `5.MES仿真对接界面.png` | MES 仿真对接说明 |
| 6 | `6.FaultSim故障仿真面板.png` | FaultSim 故障仿真说明 |
| 7 | `7.磁盘监控&分级日志界面.png` | 磁盘监控与分级日志说明 |
| 8 | `8.看门狗进程运行界面.png` | WatchDog 守护进程说明 |
| 9 | `9.HighEnd版Web远程看板.png` | HighEnd Web 远程看板说明 |
| 10 | `10.离线部署工具界面.png` | 离线部署工具说明 |

历史离线闭环验证截图目录：

`D:\TestReport\OfflineClosedLoop\screenshots`

离线闭环验收报告：

`D:\TestReport\OfflineClosedLoop\VisionPLC_Fusion_离线闭环仿真验收报告.md`

## 13. 最短记忆版

- Light：启动 `VisionPLC.DemoLight.WinForms.exe`，固定 `suxiaolan`，不能切用户。
- Standard：启动 `VisionPLC.DemoStandard.WinForms.exe`，用 `operator / technician / admin` 切用户。
- HighEnd：启动 `VisionPLC.DemoHighEnd.Wpf.exe`，用 `operator / technician / admin`，主要展示大屏。
- 切换用户：选下拉框后必须点 `登录`。
- 故障演示：先启动 Standard，再启动 FaultSim。
- 数据报表：先在 Standard 造数据，再启动 DataStorage WPF。



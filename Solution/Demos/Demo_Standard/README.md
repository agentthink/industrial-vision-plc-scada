# VisionPLC Demo_Standard 商用 WinForms 标准版

## 1. 项目定位

`Demo_Standard` 是基于《四层架构设计文档》的商用标准版 WinForms 解决方案，保留完整业务模块，适合用于客户演示、售前评审和标准产线二次开发。

## 2. 解决方案结构

```text
Solution\Demo_Standard
├── VisionPLC.DemoStandard.sln
├── README.md
├── src
│   ├── VisionPLC.DemoStandard.Core
│   └── VisionPLC.DemoStandard.WinForms
└── tests
    └── VisionPLC.DemoStandard.Tests
```

解决方案已引用公共类库：

```text
D:\work\VisionPLC Fusion\Code\src\VisionPLC.CommonCore\VisionPLC.CommonCore.csproj
```

## 3. 已落地模块

| 模块 | 实现位置 |
| --- | --- |
| 三级岗位权限 | `StandardPermissionService` |
| 登录账号初始化 | `AccountInitializer` |
| 分级报警 | `StandardAlarmService` |
| 多 PLC 站点 | `MultiPlcStationService` |
| 双数据库自动备份 | `DualDatabaseBackupService` |
| MES HTTP 上报 | `MesHttpReportService` |
| OCR/尺寸测量 | `OcrMeasurementService` |
| 柏拉图报表 | `ParetoReportService` |
| 产品配方管理 | `RecipeManagementService` |
| 操作审计日志 | `StandardAuditService` |
| 故障仿真面板 | `StandardFaultSimulationService` + WinForms `故障仿真` 页 |
| 图片自动清理 | `ImageCleanupService` |
| 全年报警导出 | `StandardAlarmService.BuildAnnualExportRows` + EPPlus 导出 |

## 4. 默认账号

| 账号 | 姓名 | 权限 |
| --- | --- | --- |
| operator | 苏晓岚 | 操作工 |
| technician | 周明远 | 技术员 |
| admin | 林启航 | 管理员 |

权限规则：

```text
操作工：实时检测、基础报警查看
技术员：报警恢复、配方维护、MES 上报、故障仿真
管理员：数据库备份、全年报警导出、图片清理
```

## 5. 多 Tab 页面

| 页面 | 功能 |
| --- | --- |
| 实时检测 | 多 PLC 站点、OCR/尺寸测量、检测审计 |
| 报警管理 | 分级报警触发、恢复、全年报警导出 |
| 产品配方 | 配方保存与列表展示 |
| MES配置 | MES HTTP 上报演示 |
| 数据报表 | 柏拉图报表、双数据库备份计划、图片清理 |
| 故障仿真 | 独立故障启动与停止 |

## 6. MySQL 配置

默认连接：

```text
Server=127.0.0.1;Port=3306;Database=visionplc_standard;Uid=root;Pwd=12345678;Allow User Variables=True;
```

数据库初始化代码会创建：

```text
visionplc_standard
visionplc_standard_archive
```

并生成基础表：

```text
Users
Alarms
Recipes
AuditLogs
```

可通过环境变量覆盖：

```powershell
$env:VISIONPLC_STANDARD_MYSQL_SERVER="Server=127.0.0.1;Port=3306;Uid=root;Pwd=12345678;Allow User Variables=True;"
$env:VISIONPLC_STANDARD_MYSQL="Server=127.0.0.1;Port=3306;Database=visionplc_standard;Uid=root;Pwd=12345678;Allow User Variables=True;"
$env:VISIONPLC_STANDARD_BACKUP="D:\work\VisionPLC Fusion\Code\Solution\Demo_Standard\Backup"
```

## 7. 编译与测试

```powershell
cd "D:\work\VisionPLC Fusion\Code"
dotnet build "Solution\Demo_Standard\VisionPLC.DemoStandard.sln" --configuration Release
dotnet test "Solution\Demo_Standard\VisionPLC.DemoStandard.sln" --configuration Release --no-build
```

当前验证结果：

```text
构建：0 个警告，0 个错误
测试：5/5 通过
```

## 8. 运行

```powershell
dotnet run --project "Solution\Demo_Standard\src\VisionPLC.DemoStandard.WinForms\VisionPLC.DemoStandard.WinForms.csproj" --configuration Release
```

推荐演示顺序：

1. 使用 `operator` 登录，执行实时检测。
2. 使用 `technician` 登录，恢复报警、维护配方、执行 MES 上报、启动故障仿真。
3. 使用 `admin` 登录，生成双数据库备份计划、导出全年报警、执行图片自动清理。

# Module3_UIAuthAlarm 交付说明

## 模块范围

模块路径：`D:\work\VisionPLC Fusion\Code\Module3_UIAuthAlarm`

本模块包含权限、报警、审计日志、Light/Standard WinForms 界面、HighEnd WPF 4K 大屏界面、数据库脚本、版本编译脚本和单元测试。

## 项目结构

- `src/Common.Auth`：BCrypt 密码、固定账号、登录校验、三级 RBAC、越权拦截。
- `src/Common.Alarm`：三级报警、故障仿真、手动复位、历史查询、Excel 导出。
- `src/Common.Log`：操作审计日志、MySQL 建表初始化。
- `src/Module3.Light.WinForms`：Light 简易 WinForms 界面，仅保留画面、产量和记录。
- `src/Module3.Standard.WinForms`：Standard 主界面，包含工位 Tab、相机画面、三色状态灯、产量良率、检测记录、全局报警栏、故障仿真按钮和权限灰化。
- `src/Module3.HighEnd.Wpf`：HighEnd 4K 大屏界面，包含产线分区、仪表盘、趋势图、远程报表入口和报警推送接口点位。
- `database/init_module3_uiauthalarm.sql`：MySQL8.0 建库建表脚本。
- `build/Build-Module3.ps1`：Light/Standard/HighEnd 版本发布脚本。
- `tests/Module3.Tests`：权限、审计、报警三类自动化测试。

## 内置账号

| 角色 | 姓名 | 账号 | 默认密码 | 权限 |
| --- | --- | --- | --- | --- |
| 操作工 | 苏晓岚 | `suxiaolan` | `Operator@123` | 画面查看、产量查看、历史查询 |
| 技术员 | 顾承宇 | `guchengyu` | `Technician@123` | 操作工权限、视觉工艺参数、相机参数、故障复位 |
| 管理员 | 程景鸿 | `chengjinghong` | `Admin@123` | 全功能权限 |

密码通过 BCrypt 保存，禁止明文落库。

## 数据库初始化

执行脚本：

```powershell
mysql -uroot -p12345678 < D:\work\VisionPLC Fusion\Code\Module3_UIAuthAlarm\database\init_module3_uiauthalarm.sql
```

建表范围：

- `auth_alarm_users`
- `auth_alarm_audit_logs`
- `auth_alarm_records`
- `auth_alarm_station_data`

## 版本发布

```powershell
powershell -ExecutionPolicy Bypass -File .\build\Build-Module3.ps1 -Version Light
powershell -ExecutionPolicy Bypass -File .\build\Build-Module3.ps1 -Version Standard
powershell -ExecutionPolicy Bypass -File .\build\Build-Module3.ps1 -Version HighEnd
```

## 验收结果

自动化验收项：

- `PermissionIsolationUnauthorizedTest`
- `AuditLogIntegrityTest`
- `AlarmTriggerFullFlowTest`

运行命令：

```powershell
dotnet test D:\work\VisionPLC Fusion\Code\Module3_UIAuthAlarm\Module3_UIAuthAlarm.sln -c Release
```

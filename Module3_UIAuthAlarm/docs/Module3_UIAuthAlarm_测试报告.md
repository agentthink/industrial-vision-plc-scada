# Module3_UIAuthAlarm 自动化测试报告

## 测试环境

- 项目路径：`D:\work\VisionPLC Fusion\Code\Module3_UIAuthAlarm`
- 框架：`.NET 8`
- 测试框架：`xUnit`
- 数据库脚本：`database/init_module3_uiauthalarm.sql`
- 测试结果文件：`tests/Module3.Tests/TestResults/Module3_TestResult.trx`

## 构建结果

命令：

```powershell
dotnet build D:\work\VisionPLC Fusion\Code\Module3_UIAuthAlarm\Module3_UIAuthAlarm.sln -c Release --no-restore -m:1 -v:minimal
```

结果：通过，0 警告，0 错误。

## 单元测试结果

命令：

```powershell
dotnet test D:\work\VisionPLC Fusion\Code\Module3_UIAuthAlarm\Module3_UIAuthAlarm.sln -c Release --no-build --logger "trx;LogFileName=Module3_TestResult.trx"
```

结果：通过 3，失败 0，跳过 0。

| 测试项 | 结果 | 覆盖内容 |
| --- | --- | --- |
| `PermissionIsolationUnauthorizedTest` | PASS | 苏晓岚、顾承宇、程景鸿三类账号权限边界、越权拦截、BCrypt 非明文密码 |
| `AuditLogIntegrityTest` | PASS | 操作人、时间、原值、新值、本机 IP、工位和操作码完整记录 |
| `AlarmTriggerFullFlowTest` | PASS | PLC断线、相机离线、急停仿真，报警通知、入库仓储、复位和历史留存 |

## 版本部署包

| 版本 | 输出路径 |
| --- | --- |
| Light | `D:\work\VisionPLC Fusion\Code\Module3_UIAuthAlarm\publish\Light` |
| Standard | `D:\work\VisionPLC Fusion\Code\Module3_UIAuthAlarm\publish\Standard` |
| HighEnd | `D:\work\VisionPLC Fusion\Code\Module3_UIAuthAlarm\publish\HighEnd` |

## 验收结论

Module3_UIAuthAlarm 的源码、数据库脚本、三版本界面工程、权限/审计/报警公共封装、自动化测试和部署包已生成。当前自动化验收通过。

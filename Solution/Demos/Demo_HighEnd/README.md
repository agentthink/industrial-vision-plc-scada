# VisionPLC Demo_HighEnd WPF MVVM 高端版

## 1. 项目定位

`Demo_HighEnd` 是基于四层架构的高端 WPF MVVM 演示方案。该版本不重复实现商用业务逻辑，直接复用：

```text
Solution\Demo_Standard\src\VisionPLC.DemoStandard.Core
D:\work\VisionPLC Fusion\Code\src\VisionPLC.CommonCore
```

上层仅替换为 WPF MVVM 架构，并新增高端可视化与扩展接口。

## 2. 解决方案结构

```text
Solution\Demo_HighEnd
├── VisionPLC.DemoHighEnd.sln
├── README.md
└── src
    └── VisionPLC.DemoHighEnd.Wpf
        ├── MainWindow.xaml
        ├── MainWindow.xaml.cs
        ├── Mvvm
        ├── Services
        └── ViewModels
```

## 3. 复用关系

| 能力 | 来源 |
| --- | --- |
| 权限、报警、MES、配方、报表、备份、故障仿真 | `Demo_Standard.Core` |
| IoT 抽象、报警模型、权限模型、底层驱动工具 | `CommonCore` |
| WPF 页面、MVVM、4K 可视化、多设备监控 | `Demo_HighEnd.Wpf` |

## 4. 新增高端模块

| 模块 | 实现 |
| --- | --- |
| 4K 大屏可视化 | `MainWindow.xaml` + `MainViewModel` |
| OPC UA/MQTT 物联网 | `HighEndIotGateway`，复用 `CommonCore.IIoTDriver` |
| HALCON/3D 视觉预留接口 | `IAdvancedVisionAdapter` / `Halcon3DVisionAdapter` |
| 机器人联动接口 | `IRobotLinkAdapter` / `RobotLinkAdapter` |
| Web 报表看板入口 | `WebReportDashboardService` |
| 统信/麒麟兼容分支 | `PlatformCompatibilityService` |
| 多相机同步展示 | `CameraTile` 数据绑定 |
| 产线 3D 模拟预留视图 | `ThreeDSceneItems` 数据绑定 |

## 5. 页面说明

| 页面 | 功能 |
| --- | --- |
| 4K大屏可视化 | 产量、良率、稼动率、节拍、多相机同步、3D 预留视图 |
| 多设备集中监控 | PLC、机器人、IoT 网关集中状态 |
| IoT与Web报表 | OPC UA/MQTT 预连接、远程报表入口 |
| 报警与故障仿真 | 报警列表、3D 相机故障仿真 |

## 6. 信创兼容策略

WPF 客户端本体面向 Windows 工业上位机。代码中已增加统信/麒麟检测分支：

```text
WindowsWpf
UosKylinCompatible
UnknownLinux
Unsupported
```

后续如需迁移到统信/麒麟，可保留 `Demo_Standard.Core` 与 `CommonCore`，将 WPF UI 替换为 Avalonia、Web 前端或国产桌面 UI 外壳。

## 7. 编译运行

```powershell
cd "D:\work\VisionPLC Fusion\Code"
dotnet build "Solution\Demo_HighEnd\VisionPLC.DemoHighEnd.sln" --configuration Release
dotnet run --project "Solution\Demo_HighEnd\src\VisionPLC.DemoHighEnd.Wpf\VisionPLC.DemoHighEnd.Wpf.csproj" --configuration Release
```

当前验证结果：

```text
构建：0 个警告，0 个错误
```

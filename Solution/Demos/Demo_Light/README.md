# VisionPLC Demo_Light 轻量化演示说明

## 1. 项目定位

`Demo_Light` 是基于四层工业架构裁剪后的 WinForms 轻量化演示方案，仅保留视觉 PLC 上位机最小闭环：

```text
虚拟 Modbus/PLC 来料触发
-> 虚拟相机取图
-> 仿真 YOLO 检测
-> PLC OK/NG 结果回写
-> MySQL 检测记录存储
-> WinForms 良率统计与记录展示
```

已移除权限、MES、多相机、OPC UA、OCR、尺寸测量等复杂模块。

## 2. 目录结构

```text
Solution\Demo_Light
├── VisionPLC.DemoLight.sln
├── README.md
└── src
    └── VisionPLC.DemoLight.WinForms
        ├── MainForm.cs
        ├── AppSettings.cs
        ├── Models
        └── Services
```

该解决方案强制引用：

```text
D:\work\VisionPLC Fusion\Code\src\VisionPLC.CommonCore\VisionPLC.CommonCore.csproj
```

## 3. MySQL 配置

默认连接配置：

```text
Server=127.0.0.1;Port=3306;Database=visionplc_light;Uid=root;Pwd=12345678;Allow User Variables=True;
```

程序初始化时会自动创建数据库：

```text
visionplc_light
```

自动创建表：

```text
Operators
InspectionRecords
```

内置操作工账号：

| 账号 | 姓名 | 角色 |
| --- | --- | --- |
| suxiaolan | 苏晓岚 | Operator |

如需替换数据库连接，可设置环境变量：

```powershell
$env:VISIONPLC_LIGHT_MYSQL_SERVER="Server=127.0.0.1;Port=3306;Uid=root;Pwd=12345678;Allow User Variables=True;"
$env:VISIONPLC_LIGHT_MYSQL="Server=127.0.0.1;Port=3306;Database=visionplc_light;Uid=root;Pwd=12345678;Allow User Variables=True;"
```

## 4. 运行方式

```powershell
cd "D:\work\VisionPLC Fusion\Code"
dotnet build "Solution\Demo_Light\VisionPLC.DemoLight.sln" --configuration Release
dotnet run --project "Solution\Demo_Light\src\VisionPLC.DemoLight.WinForms\VisionPLC.DemoLight.WinForms.csproj" --configuration Release
```

启动窗体后：

1. 点击 `初始化数据库/产线`。
2. 点击 `单次触发检测` 可执行一次闭环。
3. 点击 `一键启动虚拟产线` 可连续仿真来料检测。
4. 点击 `停止仿真` 停止自动流程。

## 5. UI 模块

| 区域 | 功能 |
| --- | --- |
| 相机画面 | 显示虚拟相机当前帧和 OK/NG 结果 |
| 产量统计 | 显示总产量、OK 数、NG 数、良率 |
| 检测记录列表 | 显示最近 50 条 MySQL 入库记录 |
| 仿真操作面板 | 初始化、单次检测、一键启动、停止 |

## 6. 编译验证

当前验证命令：

```powershell
dotnet build "D:\work\VisionPLC Fusion\Code\Solution\Demo_Light\VisionPLC.DemoLight.sln" --configuration Release
```

当前结果：

```text
0 个警告
0 个错误
```

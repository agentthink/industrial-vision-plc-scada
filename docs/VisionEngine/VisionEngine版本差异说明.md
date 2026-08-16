# VisionEngine 版本差异说明

## 1. 编译条件总览

`VisionEngine` 通过编译常量控制三套 Demo 的功能边界：

| 版本 | 编译常量 | 输出目录 | 功能定位 |
| --- | --- | --- | --- |
| Demo_Light | `LIGHT_VERSION` | `Output/Demo_Light` | 轻量演示，仅保留基础视觉闭环 |
| Demo_Standard | `STANDARD_VERSION` | `Output/Demo_Standard` | 商用标准版，增加 OCR、测量和归档 |
| Demo_HighEnd | `HIGHEND_VERSION` | `Output/Demo_HighEnd` | 高端版，开放 HALCON 和 3D 视觉预留接口 |

## 2. Demo_Light 功能边界

启用功能：

- 双相机采集
- 虚拟相机图集循环播放
- 真实相机基础采集
- 多相机同步采集
- 图像预处理
- 基础 YOLO ONNX 缺陷检测
- YOLO 缺陷框绘制
- 模型热加载基础框架
- 图片异步写盘
- 磁盘监控和分级日志

禁用功能：

- OCR 字符识别
- 工件尺寸测量
- 缺陷等级高级判定
- 图片自动归档和过期清理
- HALCON 桥接
- 3D 点云解析

发布命令：

```powershell
dotnet publish CommonCore/VisionEngine -c Release -p:DefineConstants=LIGHT_VERSION -o ./Output/Demo_Light
```

## 3. Demo_Standard 功能边界

启用功能：

- Light 全部功能
- OCR 字符识别
- 工件尺寸像素到物理尺寸换算
- 缺陷等级判定
- 图片自动归档
- 定时清理过期图片
- NG 图片独立分类存储

禁用功能：

- HALCON 桥接
- 3D 点云解析
- 第三方高端算法接口

发布命令：

```powershell
dotnet publish CommonCore/VisionEngine -c Release -p:DefineConstants=STANDARD_VERSION -o ./Output/Demo_Standard
```

## 4. Demo_HighEnd 功能边界

启用功能：

- Standard 全部功能
- HALCON 算法调用桥接接口
- 3D 深度图点云解析
- XYZ 文本点云解析
- 第三方算法接口预留

说明：

- `HalconAdapter` 当前采用反射检测 `HalconDotNet`，公共 `VisionEngine` 不强制依赖现场 HALCON SDK。
- `ThreeDPointCloudParser` 当前提供深度图和 XYZ 文本解析能力，后续可接入 3D 相机厂商 SDK。

发布命令：

```powershell
dotnet publish CommonCore/VisionEngine -c Release -p:DefineConstants=HIGHEND_VERSION -o ./Output/Demo_HighEnd
```

## 5. 已验证编译结果

最近执行命令：

```powershell
dotnet build CommonCore/VisionEngine -c Release
```

结果：

- `VisionPLC.CommonCore.dll` 编译成功
- `VisionEngine.dll` 编译成功
- `0` 警告
- `0` 错误

## 6. UI 集成现状

当前 `Demo_HighEnd` WPF 项目是 4K 大屏、设备状态、IoT、报警与故障仿真框架界面。

已具备：

- WPF 主程序可编译
- 4K 大屏框架
- 多相机卡片展示框架
- IoT OPC UA/MQTT 预留 Tab
- HALCON/3D 预留说明

尚未完成：

- `Demo_HighEnd.Wpf` 项目尚未引用 `CommonCore/VisionEngine/VisionEngine.csproj`
- 界面尚未提供置信度 Slider
- 界面尚未绑定 `ModelHotLoader`
- 界面尚未从 `CommonCore/VisionEngine/SimResource` 自动加载 OK/NG 图集
- 界面尚未展示 YOLO 标注图动态隐藏/显示效果

因此，当前不能把“拖动置信度滑块动态过滤缺陷”和“运行中替换模型文件后 UI 推理结果同步更新”判定为界面实测通过。


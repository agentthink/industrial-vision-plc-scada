# SimResource 资源目录规范

本目录用于笔记本零硬件仿真视觉检测 Demo，不提交大模型和大图集到代码仓库。

推荐目录：

```text
SimResource
├── Models
│   ├── yolov8_defect.onnx
│   └── yolov10_defect.onnx
├── Images
│   ├── SMT
│   │   ├── OK
│   │   └── NG
│   └── BatteryPlastic
│       ├── OK
│       └── NG
└── VirtualCameraImageLoopTemplate.cs
```

资源要求：

| 资源 | 标准 |
| --- | --- |
| YOLOv8/v10 ONNX模型 | 固定输入尺寸、类别字典、置信度阈值，模型文件放入 `Models` |
| SMT OK/NG图集 | OK 50张、NG 50张，统一使用 jpg/png/bmp |
| 锂电塑胶 OK/NG图集 | OK 50张、NG 50张，统一使用 jpg/png/bmp |
| 虚拟相机 | 使用 `VirtualCameraImageLoopTemplate.cs` 按固定节拍循环读取图集 |

大文件过滤建议：

```gitignore
Code/SimResource/Models/*.onnx
Code/SimResource/Images/**/*.jpg
Code/SimResource/Images/**/*.jpeg
Code/SimResource/Images/**/*.png
Code/SimResource/Images/**/*.bmp
Code/Tools/OfflineNuGet/
```

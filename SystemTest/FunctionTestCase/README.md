# FunctionTestCase

用例数量：25

| 用例ID | 模块 | 测试场景 | 优先级 | 自动化 |
| --- | --- | --- | --- | --- |
| DAT-FT-001 | DataStorage数据MES | SQLite/MySQL一键切换 | P0 | 半自动 |
| DAT-FT-002 | DataStorage数据MES | 全数据表双向追溯 | P0 | 半自动 |
| DAT-FT-003 | DataStorage数据MES | 图表渲染 | P1 | 半自动 |
| DAT-FT-004 | DataStorage数据MES | 定时自动导出共享文件夹 | P1 | 半自动 |
| DAT-FT-005 | DataStorage数据MES | MES标准JSON上报 | P0 | 半自动 |
| PLC-FT-001 | PLC通信联动 | Modbus TCP/S7协议切换 | P0 | 半自动 |
| PLC-FT-002 | PLC通信联动 | 多PLC站点配置 | P0 | 半自动 |
| PLC-FT-003 | PLC通信联动 | 3秒心跳断线重试 | P0 | 半自动 |
| PLC-FT-004 | PLC通信联动 | 缓存持久化重启不丢数据 | P0 | 是 |
| PLC-FT-005 | PLC通信联动 | 虚拟PLC点位导入 | P1 | 是 |
| TOOL-FT-001 | ToolsCommon稳定工具 | 看门狗心跳检测缓存保数据 | P0 | 半自动 |
| TOOL-FT-002 | ToolsCommon稳定工具 | 磁盘阈值自定义 | P1 | 半自动 |
| TOOL-FT-003 | ToolsCommon稳定工具 | log4net三级日志分割清理 | P0 | 是 |
| TOOL-FT-004 | ToolsCommon稳定工具 | FaultSim一键触发全部异常 | P0 | 半自动 |
| TOOL-FT-005 | ToolsCommon稳定工具 | 离线部署脚本/批处理/打包工具 | P1 | 半自动 |
| UIA-FT-001 | UI权限报警审计 | 三级RBAC账号登录锁定 | P0 | 半自动 |
| UIA-FT-002 | UI权限报警审计 | 操作日志全字段记录 | P0 | 半自动 |
| UIA-FT-003 | UI权限报警审计 | 报警分级弹窗/蜂鸣 | P0 | 半自动 |
| UIA-FT-004 | UI权限报警审计 | 报警记录查询与Excel导出 | P1 | 半自动 |
| UIA-FT-005 | UI权限报警审计 | HighEnd大屏看板展示 | P1 | 半自动 |
| VIS-FT-001 | VisionEngine视觉模块 | 虚实相机切换 | P0 | 半自动 |
| VIS-FT-002 | VisionEngine视觉模块 | 图像预处理算法 | P1 | 是 |
| VIS-FT-003 | VisionEngine视觉模块 | ONNX模型完整性校验 | P0 | 是 |
| VIS-FT-004 | VisionEngine视觉模块 | NG图片归档定时清理 | P1 | 是 |
| VIS-FT-005 | VisionEngine视觉模块 | OCR/尺寸测量/HALCON拓展接口 | P1 | 半自动 |

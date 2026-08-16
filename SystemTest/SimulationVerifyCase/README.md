# SimulationVerifyCase

用例数量：28

| 用例ID | 模块 | 测试场景 | 优先级 | 自动化 |
| --- | --- | --- | --- | --- |
| DAT-EX-001 | DataStorage数据MES | 数据库故障异常 | P0 | 半自动 |
| DAT-EX-002 | DataStorage数据MES | 备份文件损坏 | P1 | 是 |
| DAT-EX-003 | DataStorage数据MES | MES长期离线缓存 | P1 | 是 |
| DAT-SIM-001 | DataStorage数据MES | 连续100次虚拟检测入库 | P0 | 是 |
| DAT-SIM-002 | DataStorage数据MES | Excel批次良率完整导出 | P0 | 是 |
| DAT-SIM-003 | DataStorage数据MES | 本地仿真MES接收上报 | P0 | 是 |
| PLC-SIM-001 | PLC通信联动 | Modbus Slave来料拍照闭环 | P0 | 半自动 |
| PLC-SIM-002 | PLC通信联动 | 急停联锁停机 | P0 | 半自动 |
| PLC-SIM-003 | PLC通信联动 | 断线缓存恢复补发全流程 | P0 | 半自动 |
| SIM-ACC-001 | 离线仿真验收 | PLC仿真验收 | P0 | 半自动 |
| SIM-ACC-002 | 离线仿真验收 | 视觉仿真验收 | P0 | 半自动 |
| SIM-ACC-003 | 离线仿真验收 | 权限报警仿真 | P0 | 半自动 |
| SIM-ACC-004 | 离线仿真验收 | 数据MES仿真 | P0 | 是 |
| SIM-ACC-005 | 离线仿真验收 | 稳定性工具仿真 | P0 | 半自动 |
| TOOL-EX-001 | ToolsCommon稳定工具 | 日志丢失异常 | P1 | 半自动 |
| TOOL-EX-002 | ToolsCommon稳定工具 | 看门狗进程崩溃兜底 | P1 | 半自动 |
| TOOL-SIM-001 | ToolsCommon稳定工具 | PLC断线告警缓存补发 | P0 | 半自动 |
| TOOL-SIM-002 | ToolsCommon稳定工具 | 磁盘满溢预警停止NG图片存储 | P0 | 半自动 |
| TOOL-STAB-001 | ToolsCommon稳定工具 | 7x24小时稳定性压测 | P2 | 半自动 |
| UIA-IATF-001 | UI权限报警审计 | IATF16949追溯合规专项 | P0 | 半自动 |
| UIA-SIM-001 | UI权限报警审计 | 多账号权限隔离验收 | P0 | 半自动 |
| UIA-SIM-002 | UI权限报警审计 | 相机离线红色报警 | P0 | 半自动 |
| VIS-EX-001 | VisionEngine视觉模块 | 模型文件损坏异常 | P0 | 是 |
| VIS-EX-002 | VisionEngine视觉模块 | 相机断线异常 | P0 | 半自动 |
| VIS-EX-003 | VisionEngine视觉模块 | 高并发图像写入阻塞 | P1 | 是 |
| VIS-SIM-001 | VisionEngine视觉模块 | 虚拟图集OK/NG自动识别 | P0 | 半自动 |
| VIS-SIM-002 | VisionEngine视觉模块 | 置信度阈值过滤 | P0 | 半自动 |
| VIS-SIM-003 | VisionEngine视觉模块 | 无重启切换AI模型 | P0 | 半自动 |

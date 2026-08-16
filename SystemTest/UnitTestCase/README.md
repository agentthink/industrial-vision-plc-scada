# UnitTestCase

用例数量：20

| 用例ID | 模块 | 测试场景 | 优先级 | 自动化 |
| --- | --- | --- | --- | --- |
| DAT-UT-001 | DataStorage数据MES | 数据库并发读写事务 | P0 | 是 |
| DAT-UT-002 | DataStorage数据MES | 自动备份恢复 | P0 | 是 |
| DAT-UT-003 | DataStorage数据MES | 多条件报表统计 | P0 | 是 |
| DAT-UT-004 | DataStorage数据MES | Excel导出完整性 | P0 | 是 |
| DAT-UT-005 | DataStorage数据MES | MES断网缓存补发 | P0 | 是 |
| PLC-UT-001 | PLC通信联动 | 单PLC寄存器读写 | P0 | 是 |
| PLC-UT-002 | PLC通信联动 | PLC批量读写 | P0 | 是 |
| PLC-UT-003 | PLC通信联动 | 断线重连缓存补发 | P0 | 是 |
| PLC-UT-004 | PLC通信联动 | 多PLC并发通信 | P1 | 是 |
| PLC-UT-005 | PLC通信联动 | 急停/来料信号联动 | P0 | 是 |
| TOOL-UT-001 | ToolsCommon稳定工具 | 看门狗卡死重启 | P0 | 是 |
| TOOL-UT-002 | ToolsCommon稳定工具 | 磁盘低容量预警停图 | P0 | 是 |
| TOOL-UT-003 | ToolsCommon稳定工具 | 全故障仿真报警记录完整性 | P0 | 是 |
| UIA-UT-001 | UI权限报警审计 | 三账号越权拦截 | P0 | 是 |
| UIA-UT-002 | UI权限报警审计 | 参数修改审计完整性 | P0 | 是 |
| UIA-UT-003 | UI权限报警审计 | 故障报警弹窗与声音 | P0 | 是 |
| VIS-UT-001 | VisionEngine视觉模块 | 虚拟相机循环取图 | P0 | 是 |
| VIS-UT-002 | VisionEngine视觉模块 | YOLO模型推理缺陷标注 | P0 | 是 |
| VIS-UT-003 | VisionEngine视觉模块 | 模型热加载切换 | P0 | 是 |
| VIS-UT-004 | VisionEngine视觉模块 | 多路相机同步采集并发 | P1 | 是 |

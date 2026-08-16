# PLC模块整机联调自测步骤

## 1. 前置环境

1. 使用管理员权限启动 Modbus Slave 7.4。
2. 新建 Modbus TCP Slave，监听 `127.0.0.1:502`。
3. 按 `D:\work\VisionPLC Fusion\Code\Tools\SimResource\ModbusSlave_RegisterMap.csv` 建立点位。
4. Coil 区建立 `00001` 到 `00008`。
5. Holding Register 区建立 `40001` 到 `40010`。
6. 保持所有默认值为 `0`，其中 `RecipeId=1`、`ModelVersionMajor=1`、`ModelVersionMinor=0`。

## 2. 点位核对

| 地址 | 点位 | 类型 | 校验用途 |
| --- | --- | --- | --- |
| 00001 | IncomingTrigger | Coil | 模拟来料到位 |
| 00002 | VisionBusy | Coil | 上位机检测忙碌状态 |
| 00003 | VisionDone | Coil | 检测完成回写 |
| 00004 | ResultOK | Coil | OK 结果回写 |
| 00005 | ResultNG | Coil | NG 结果回写 |
| 00006 | EmergencyStop | Coil | 急停输入 |
| 00007 | FaultReset | Coil | 故障复位 |
| 00008 | Heartbeat | Coil | 上位机心跳翻转 |
| 40001 | PartId | UInt16 | 工件编号 |
| 40003 | DefectCode | UInt16 | 缺陷编码 |
| 40004 | AlarmCode | UInt16 | 报警编码 |
| 40005 | CycleTimeMs | UInt16 | 检测节拍 |
| 40006 | OkCount | UInt16 | OK 累计 |
| 40007 | NgCount | UInt16 | NG 累计 |

## 3. 自动化联调测试

在项目根目录执行：

```powershell
dotnet test "D:\work\VisionPLC Fusion\Code\tests\CommonCore.UnitTest\CommonCore.UnitTest.csproj" --configuration Release --filter "FullyQualifiedName~PlcMachineEndToEndIntegrationTests"
```

自动化测试覆盖：

| 用例 | 覆盖内容 | 合格标准 |
| --- | --- | --- |
| PLC-E2E-001 | 来料信号触发视觉流程并回写 OK | `VisionDone=1`、`ResultOK=1`、`OkCount=1` |
| PLC-E2E-002 | 视觉 NG 判定回写缺陷编码 | `ResultNG=1`、`DefectCode=37`、`NgCount=1` |
| PLC-E2E-003 | 急停联锁 | 不启动放行，`AlarmCode=9001` |
| PLC-E2E-004 | 断线重连和缓存补发 | 断线期间缓存 3 条，恢复后缓存清空、无重复 |

## 4. 人工 Modbus Slave 闭环步骤

### 4.1 来料信号闭环

1. 确认上位机 Demo 已连接 `127.0.0.1:502`。
2. 在 Modbus Slave 将 `IncomingTrigger(00001)` 置为 `1`。
3. 查看上位机实时检测页是否进入拍照/检测流程。
4. 检查 `VisionBusy(00002)` 是否短暂置位。
5. 检查 `VisionDone(00003)` 是否置为 `1`。

### 4.2 检测结果回写

1. 触发一次 OK 检测。
2. 检查 `ResultOK(00004)=1`、`ResultNG(00005)=0`、`DefectCode(40003)=0`。
3. 触发一次 NG 检测。
4. 检查 `ResultOK(00004)=0`、`ResultNG(00005)=1`、`DefectCode(40003)>0`。

### 4.3 急停安全联锁

1. 在 Modbus Slave 将 `EmergencyStop(00006)` 置为 `1`。
2. 再将 `IncomingTrigger(00001)` 置为 `1`。
3. 上位机不得启动检测放行。
4. 检查 UI 是否显示急停/停机状态。
5. 检查 `AlarmCode(40004)` 是否写入急停报警码。
6. 将 `EmergencyStop(00006)` 置为 `0`，再将 `FaultReset(00007)` 置为 `1`，确认流程恢复 Ready。

### 4.4 断线重连和缓存补发

1. 保持 Demo 正常连接 Modbus Slave。
2. 停止 Modbus Slave 或断开连接。
3. 触发多条模拟检测结果。
4. 检查上位机状态进入 Offline，缓存文件生成到 `Data\PlcCache`。
5. 重新启动 Modbus Slave 并恢复 `127.0.0.1:502`。
6. 检查上位机自动恢复 Online。
7. 检查缓存记录按时间顺序补发，缓存文件清空，无重复、无丢失。

## 5. 分版本验收

| 版本 | 验收点 | 合格标准 |
| --- | --- | --- |
| Demo_Light | 单 Modbus 虚拟 PLC | 可跑通单站闭环，界面无 S7 协议和多站点新增入口 |
| Demo_Standard | 双协议和多站点 | Modbus TCP、S7 均可选择，多站点配置、缓存参数、补发日志可见 |
| Demo_HighEnd | 标准版复用和 IoT 预留 | PLC 功能复用标准版，OPC UA/MQTT 占位接口和 WPF Tab 编译正常 |


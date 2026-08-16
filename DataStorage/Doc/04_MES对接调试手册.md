# MES 对接调试手册

## 上报接口

默认地址：

```text
POST http://127.0.0.1:5099/api/mes/inspection
```

## JSON格式

```json
{
  "workOrderNo": "WO-MES",
  "productSn": "SN-MES-001",
  "isOk": true,
  "defectCode": "",
  "stationCode": "ST01",
  "deviceState": "Running",
  "timestamp": "2026-06-29T12:00:00+08:00"
}
```

## 离线缓存

MES网络异常、HTTP失败、超时异常会写入 `MesOutboxMessages` 本地缓存表。

恢复后调用：

```csharp
await mesClient.FlushCachedAsync();
```

模块会按创建时间批量补发，记录重试次数、最后错误、补发成功时间。

## 本地仿真MES服务

`SimulatedMesServer` 可在笔记本本地启动轻量 WebApi 服务，支持离线联调演示。

测试用例 `MesNormalOfflineCacheFlushSimulationTest` 已覆盖：

- 正常上报
- 断网缓存
- 服务恢复后补发
- 仿真服务接收验证

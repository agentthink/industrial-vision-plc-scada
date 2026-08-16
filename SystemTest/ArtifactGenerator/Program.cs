using System.IO.Compression;
using System.Security;
using System.Text;

const string outputDir = @"D:\work\VisionPLC Fusion\Code\docs\10_系统全套测试用例";
const string systemTestDir = @"D:\work\VisionPLC Fusion\Code\SystemTest";

Directory.CreateDirectory(outputDir);
Directory.CreateDirectory(systemTestDir);

var cases = BuildCases();
var versionMatrix = BuildVersionMatrix();
var xlsxPath = Path.Combine(outputDir, "VisionPLC_Fusion_系统全套测试用例.xlsx");
var mdPath = Path.Combine(outputDir, "系统整体测试方案.md");
var archivePath = Path.Combine(outputDir, "VisionPLC_Fusion_SystemTest_交付归档包.zip");

WriteCaseIndexes(cases);
WriteMarkdown(mdPath, cases, versionMatrix);
WriteWorkbook(xlsxPath, cases, versionMatrix);
WriteArchive(archivePath, outputDir, systemTestDir);

Console.WriteLine($"Markdown: {mdPath}");
Console.WriteLine($"Excel: {xlsxPath}");
Console.WriteLine($"Archive: {archivePath}");
Console.WriteLine($"Cases: {cases.Count}");

static List<TestCase> BuildCases()
{
    var list = new List<TestCase>();

    Add(list, "M1", "PLC通信联动", "UnitTestCase", "PLC-UT-001", "单PLC寄存器读写", "InMemoryPlcDriver 已初始化", "连接驱动；写入 IncomingTrigger；读取同一点位", "读取值与写入值一致", "读写无异常且日志包含站点、点位、耗时", "IncomingTrigger=true", "是", "P0");
    Add(list, "M1", "PLC通信联动", "UnitTestCase", "PLC-UT-002", "PLC批量读写", "加载 ModbusSlave_RegisterMap.csv", "批量写入 PartId、RecipeId、CycleTimeMs；批量读取", "全部寄存器值一致", "批量读写成功率100%，无类型转换异常", "PartId=10001;RecipeId=2", "是", "P0");
    Add(list, "M1", "PLC通信联动", "UnitTestCase", "PLC-UT-003", "断线重连缓存补发", "虚拟PLC支持断线模拟", "断线；写入10条检测结果；恢复连接；触发补发", "缓存按时间顺序补发并清空", "无丢失、无重复、补发日志完整", "TraceId=PLC-OFF-001..010", "是", "P0");
    Add(list, "M1", "PLC通信联动", "UnitTestCase", "PLC-UT-004", "多PLC并发通信", "配置5个虚拟PLC站点", "并发读写各站点 IncomingTrigger 和 ResultOK", "站点数据互不串扰", "10分钟并发无死锁、无未处理异常", "Station=PLC-01..05", "是", "P1");
    Add(list, "M1", "PLC通信联动", "UnitTestCase", "PLC-UT-005", "急停/来料信号联动", "虚拟PLC与流程回调已绑定", "触发来料；检测中置位 EmergencyStop", "流程中止并写入报警码", "急停后禁止OK放行，报警事件触发", "EmergencyStop=true", "是", "P0");
    Add(list, "M1", "PLC通信联动", "FunctionTestCase", "PLC-FT-001", "Modbus TCP/S7协议切换", "标准版启动并打开PLC配置页", "选择 Modbus TCP 连接；切换 Siemens S7 配置；保存", "协议切换成功且配置独立保存", "错误协议不发生误连，提示清晰", "127.0.0.1:502;S7:102", "半自动", "P0");
    Add(list, "M1", "PLC通信联动", "FunctionTestCase", "PLC-FT-002", "多PLC站点配置", "标准版支持多站点", "新增进料站、下料站；配置不同IP、端口、偏移；连接", "站点均可在线并独立轮询", "站点状态、日志、缓存文件按站点隔离", "PLC-进料站/PLC-下料站", "半自动", "P0");
    Add(list, "M1", "PLC通信联动", "FunctionTestCase", "PLC-FT-003", "3秒心跳断线重试", "Modbus Slave 在线", "停止 Modbus Slave；观察3秒内状态；恢复服务", "断线识别并自动重连", "3秒周期重试，恢复后在线状态准确", "HeartbeatInterval=3s", "半自动", "P0");
    Add(list, "M1", "PLC通信联动", "FunctionTestCase", "PLC-FT-004", "缓存持久化重启不丢数据", "断线缓存写入jsonl", "断线写入检测结果；重启服务；恢复连接", "重启后加载未补发缓存并补发", "本地缓存可恢复，补发后标记完成", "Data/PlcCache/*.jsonl", "是", "P0");
    Add(list, "M1", "PLC通信联动", "FunctionTestCase", "PLC-FT-005", "虚拟PLC点位导入", "CSV点位文件存在", "导入 ModbusSlave_RegisterMap.csv；校验地址、类型、默认值", "点位模型完整生成", "缺失或重复点位给出明确错误", "Tools/SimResource/ModbusSlave_RegisterMap.csv", "是", "P1");
    Add(list, "M1", "PLC通信联动", "VersionDiffCase", "PLC-VD-001", "Demo_Light仅单Modbus虚拟PLC", "Light版本启动", "检查PLC配置入口；尝试查找S7、多站点、OPC UA/MQTT", "仅单Modbus虚拟PLC可用", "禁用功能不可见或不可调用", "DEMO_LIGHT", "半自动", "P0");
    Add(list, "M1", "PLC通信联动", "VersionDiffCase", "PLC-VD-002", "Demo_Standard双协议多站点缓存", "Standard版本启动", "配置Modbus和S7站点；模拟断线缓存补发", "双协议、多站点、缓存均可用", "所有基础商用PLC能力开放", "DEMO_STANDARD", "半自动", "P0");
    Add(list, "M1", "PLC通信联动", "VersionDiffCase", "PLC-VD-003", "Demo_HighEnd OPC UA/MQTT转发预留", "HighEnd版本启动", "进入IoT预留页；触发PLC状态变化", "OPC UA/MQTT入口或接口占位可用", "预留接口不抛未实现异常", "DEMO_HIGHEND", "半自动", "P1");
    Add(list, "M1", "PLC通信联动", "SimulationVerifyCase", "PLC-SIM-001", "Modbus Slave来料拍照闭环", "Modbus Slave监听127.0.0.1:502", "置位00001 IncomingTrigger；观察采图、推理、PLC回写", "完成来料到结果回写闭环", "ResultOK/ResultNG仅一个为1，VisionDone=1", "00001/00002/00003/40003", "半自动", "P0");
    Add(list, "M1", "PLC通信联动", "SimulationVerifyCase", "PLC-SIM-002", "急停联锁停机", "Demo连接虚拟PLC", "置位 EmergencyStop；尝试触发来料", "流程停机并报警", "不启动拍照，不写OK放行", "00006 EmergencyStop=1", "半自动", "P0");
    Add(list, "M1", "PLC通信联动", "SimulationVerifyCase", "PLC-SIM-003", "断线缓存恢复补发全流程", "Modbus闭环已跑通", "停止Modbus Slave；产生检测结果；恢复连接", "断线结果缓存并恢复补发", "待补发数量归零，TraceId不重复", "TraceId=PLC-SIM-OFF", "半自动", "P0");

    Add(list, "M2", "VisionEngine视觉模块", "UnitTestCase", "VIS-UT-001", "虚拟相机循环取图", "SimResource包含OK/NG图集", "启动VirtualCameraDevice；连续抓取20帧", "图片按目录循环输出", "帧时间戳递增，无空帧", "OK/NG sample images", "是", "P0");
    Add(list, "M2", "VisionEngine视觉模块", "UnitTestCase", "VIS-UT-002", "YOLO模型推理缺陷标注", "ONNX模型存在", "加载模型；输入NG图；执行推理和绘框", "输出缺陷框和置信度", "缺陷类别、框坐标、置信度有效", "confidence=0.5", "是", "P0");
    Add(list, "M2", "VisionEngine视觉模块", "UnitTestCase", "VIS-UT-003", "模型热加载切换", "Models/Onnx存在主模型和替换模型", "运行中替换ONNX文件；等待防抖加载", "新Session加载成功，旧Session释放", "不中断主流程，失败自动回退", "model_v1.onnx/model_v2.onnx", "是", "P0");
    Add(list, "M2", "VisionEngine视觉模块", "UnitTestCase", "VIS-UT-004", "多路相机同步采集并发", "注册4路虚拟相机", "并发CaptureSynchronizedAsync 100轮", "多相机帧时间戳对齐", "无死锁，帧差低于阈值", "Camera-01..04", "是", "P1");
    Add(list, "M2", "VisionEngine视觉模块", "FunctionTestCase", "VIS-FT-001", "虚实相机切换", "相机配置页可用", "从Virtual切换Real/USB/RTSP；保存配置；重启采集", "按配置创建对应相机实例", "不可用设备给出错误提示并回退", "CameraRunMode", "半自动", "P0");
    Add(list, "M2", "VisionEngine视觉模块", "FunctionTestCase", "VIS-FT-002", "图像预处理算法", "输入低亮度、噪声、旋转图片", "执行灰度、滤波、ROI、尺寸归一化", "输出图像符合推理输入要求", "异常参数被拦截并记录日志", "ROI=100,100,640,480", "是", "P1");
    Add(list, "M2", "VisionEngine视觉模块", "FunctionTestCase", "VIS-FT-003", "ONNX模型完整性校验", "配置MD5和BackupModel", "破坏主模型；启动加载", "检测MD5失败并回退备份模型", "主流程不中断，错误日志完整", "MD5 mismatch", "是", "P0");
    Add(list, "M2", "VisionEngine视觉模块", "FunctionTestCase", "VIS-FT-004", "NG图片归档定时清理", "AsyncImageWriter开启", "写入OK/NG图片；设置过期阈值；执行清理", "按日期目录归档并清理过期文件", "写入队列不阻塞检测主流程", "ArchiveDays=30", "是", "P1");
    Add(list, "M2", "VisionEngine视觉模块", "FunctionTestCase", "VIS-FT-005", "OCR/尺寸测量/HALCON拓展接口", "Standard/HighEnd版本资源可用", "调用OCR、Measure、HalconAdapter接口", "按版本返回结果或预留提示", "Light禁用，Standard OCR/测量可用，HighEnd HALCON接口可用", "STANDARD_VERSION/HIGHEND_VERSION", "半自动", "P1");
    Add(list, "M2", "VisionEngine视觉模块", "VersionDiffCase", "VIS-VD-001", "Light基础YOLO检测边界", "Light版本发布", "执行虚拟相机+YOLO检测；查找OCR、测量、HALCON、3D入口", "基础检测可用，高级功能禁用", "禁用功能不可被调用", "LIGHT_VERSION", "半自动", "P0");
    Add(list, "M2", "VisionEngine视觉模块", "VersionDiffCase", "VIS-VD-002", "Standard OCR尺寸测量自动清图", "Standard版本发布", "执行OCR、尺寸测量、图片归档清理", "标准版扩展功能可用", "HALCON/3D仍禁用", "STANDARD_VERSION", "半自动", "P0");
    Add(list, "M2", "VisionEngine视觉模块", "VersionDiffCase", "VIS-VD-003", "HighEnd 3D视觉接口", "HighEnd版本发布", "加载XYZ/深度图样例；调用3D解析接口", "点云解析接口返回结构化结果", "HALCON/3D入口正常且不影响公共库", "HIGHEND_VERSION", "半自动", "P1");
    Add(list, "M2", "VisionEngine视觉模块", "SimulationVerifyCase", "VIS-SIM-001", "虚拟图集OK/NG自动识别", "OK/NG测试图集存在", "循环取图并执行推理", "OK/NG分类与样本目录一致", "误判率低于验收阈值或记录人工复核", "SimResource/OK;SimResource/NG", "半自动", "P0");
    Add(list, "M2", "VisionEngine视觉模块", "SimulationVerifyCase", "VIS-SIM-002", "置信度阈值过滤", "推理结果包含多置信度框", "调整阈值0.3/0.5/0.8并推理", "低于阈值的缺陷框被过滤", "UI/日志显示阈值生效", "confidenceThreshold=0.3..0.8", "半自动", "P0");
    Add(list, "M2", "VisionEngine视觉模块", "SimulationVerifyCase", "VIS-SIM-003", "无重启切换AI模型", "模型热加载开启", "运行中替换模型文件", "无需重启即可使用新模型", "失败回退BackupModel", "Onnx hot reload", "半自动", "P0");
    Add(list, "M2", "VisionEngine视觉模块", "SimulationVerifyCase", "VIS-EX-001", "模型文件损坏异常", "主模型文件可写", "写入非法模型内容；触发加载", "完整性失败并报警", "不产生未处理异常", "corrupted onnx", "是", "P0");
    Add(list, "M2", "VisionEngine视觉模块", "SimulationVerifyCase", "VIS-EX-002", "相机断线异常", "真实/虚拟相机运行中", "停止相机源或删除图集目录", "相机离线报警触发", "采集线程退出可控，恢复后可重连", "CameraOffline", "半自动", "P0");
    Add(list, "M2", "VisionEngine视觉模块", "SimulationVerifyCase", "VIS-EX-003", "高并发图像写入阻塞", "AsyncImageWriter启用有界队列", "并发写入1000张NG图片", "队列限流且检测主流程不阻塞", "达到容量时告警或丢弃策略符合配置", "1000 images", "是", "P1");

    Add(list, "M3", "UI权限报警审计", "UnitTestCase", "UIA-UT-001", "三账号越权拦截", "内置账号已初始化", "分别登录操作工、技术员、管理员；遍历权限点", "越权操作被拦截", "按钮灰化和底层服务双重拦截", "suxiaolan/guchengyu/chengjinghong", "是", "P0");
    Add(list, "M3", "UI权限报警审计", "UnitTestCase", "UIA-UT-002", "参数修改审计完整性", "技术员或管理员登录", "修改工艺参数；读取审计日志", "日志包含操作人、时间、原值、新值、IP", "字段无缺项，密码不明文", "CameraExposure 100->120", "是", "P0");
    Add(list, "M3", "UI权限报警审计", "UnitTestCase", "UIA-UT-003", "故障报警弹窗与声音", "报警服务与通知替身已绑定", "触发PLC断线、相机离线、急停", "弹窗、蜂鸣、入库、历史留存均执行", "三级报警等级正确", "AlarmLevel=1/2/3", "是", "P0");
    Add(list, "M3", "UI权限报警审计", "FunctionTestCase", "UIA-FT-001", "三级RBAC账号登录锁定", "WinForms Standard启动", "输入错误密码3次；再输入正确密码", "错误被记录，正确账号按权限进入", "账号锁定策略符合配置", "Operator@123", "半自动", "P0");
    Add(list, "M3", "UI权限报警审计", "FunctionTestCase", "UIA-FT-002", "操作日志全字段记录", "MySQL可用", "执行参数修改、故障复位、导出操作", "审计日志实时写入数据库", "满足IATF16949追溯字段完整性", "OperationAudits", "半自动", "P0");
    Add(list, "M3", "UI权限报警审计", "FunctionTestCase", "UIA-FT-003", "报警分级弹窗/蜂鸣", "报警页面打开", "触发1级预警、2级设备故障、3级急停", "不同等级样式和联锁不同", "3级必须置顶红色并联锁停机", "Level=1/2/3", "半自动", "P0");
    Add(list, "M3", "UI权限报警审计", "FunctionTestCase", "UIA-FT-004", "报警记录查询与Excel导出", "历史报警数据存在", "按时间、工位、等级、故障类型筛选并导出", "筛选结果准确，Excel可打开", "导出字段完整且中文不乱码", "AlarmHistory.xlsx", "半自动", "P1");
    Add(list, "M3", "UI权限报警审计", "FunctionTestCase", "UIA-FT-005", "HighEnd大屏看板展示", "HighEnd WPF启动", "打开4K看板；切换报警推送区域", "产线、仪表盘、趋势、报警区域正常", "4K缩放无错位，远程入口可见", "3840x2160", "半自动", "P1");
    Add(list, "M3", "UI权限报警审计", "VersionDiffCase", "UIA-VD-001", "Light简易单账号无分级权限", "Light版本启动", "检查登录和权限页面", "仅保留简易账号和基础查看", "RBAC、审计、独立报警Tab禁用", "DEMO_LIGHT", "半自动", "P0");
    Add(list, "M3", "UI权限报警审计", "VersionDiffCase", "UIA-VD-002", "Standard三级权限独立报警页", "Standard版本启动", "登录三账号并检查报警管理页", "完整权限和报警页面可用", "无HighEnd远程推送入口", "DEMO_STANDARD", "半自动", "P0");
    Add(list, "M3", "UI权限报警审计", "VersionDiffCase", "UIA-VD-003", "HighEnd远程网页报警推送", "HighEnd版本启动", "触发报警并检查远程推送预留接口", "远程报警入口/接口可用", "复用标准版权限和日志", "DEMO_HIGHEND", "半自动", "P1");
    Add(list, "M3", "UI权限报警审计", "SimulationVerifyCase", "UIA-SIM-001", "多账号权限隔离验收", "三内置账号可登录", "操作工查按钮灰化；技术员改相机参数；管理员进系统配置", "权限边界符合规则", "底层越权调用也被拒绝", "三账号", "半自动", "P0");
    Add(list, "M3", "UI权限报警审计", "SimulationVerifyCase", "UIA-SIM-002", "相机离线红色报警", "FaultSim或报警模块可用", "一键触发相机离线；执行复位", "红色报警弹出，复位后历史可查", "蜂鸣、入库、历史留存完整", "CameraOffline", "半自动", "P0");
    Add(list, "M3", "UI权限报警审计", "SimulationVerifyCase", "UIA-IATF-001", "IATF16949追溯合规专项", "生产记录、操作日志、报警记录存在", "按产品SN反查操作人、参数变更、报警和检测记录", "追溯链完整", "SN可反查全部关键记录", "ProductSN=SN-IATF-001", "半自动", "P0");

    Add(list, "M4", "DataStorage数据MES", "UnitTestCase", "DAT-UT-001", "数据库并发读写事务", "SQLite/MySQL Helper可用", "并发写入100条检测记录并查询", "事务一致，无锁死", "失败自动回滚，记录数正确", "100 records", "是", "P0");
    Add(list, "M4", "DataStorage数据MES", "UnitTestCase", "DAT-UT-002", "自动备份恢复", "备份目录可写", "写入数据；执行备份；删除数据；恢复备份", "恢复后数据完整", "备份命名符合库名_年月日时分.bak", "visionplc_datastorage.bak", "是", "P0");
    Add(list, "M4", "DataStorage数据MES", "UnitTestCase", "DAT-UT-003", "多条件报表统计", "检测数据包含批次、型号、缺陷", "按批次、时间段、型号统计良率和缺陷TOP", "统计结果准确", "良率、饼图、柱状图、柏拉图数据一致", "Batch=BT-001", "是", "P0");
    Add(list, "M4", "DataStorage数据MES", "UnitTestCase", "DAT-UT-004", "Excel导出完整性", "报表数据存在", "执行Excel导出并读取文件", "文件可打开且字段完整", "批次号、良率、缺陷、时间均存在", "Report.xlsx", "是", "P0");
    Add(list, "M4", "DataStorage数据MES", "UnitTestCase", "DAT-UT-005", "MES断网缓存补发", "仿真MES服务可切换在线/离线", "离线提交数据；恢复服务；执行补发", "缓存批量补发成功", "重试次数、失败原因、补发日志完整", "MesOutboxMessages", "是", "P0");
    Add(list, "M4", "DataStorage数据MES", "FunctionTestCase", "DAT-FT-001", "SQLite/MySQL一键切换", "连接字符串配置完成", "在界面切换数据库类型；执行CRUD", "双库均可读写", "切换不丢配置，错误连接提示清晰", "SQLite/MySQL8", "半自动", "P0");
    Add(list, "M4", "DataStorage数据MES", "FunctionTestCase", "DAT-FT-002", "全数据表双向追溯", "生产、缺陷、报警、审计、MES数据存在", "按工单、产品SN、时间范围反查", "返回完整追溯链", "可定位视觉原图、报警、MES上报", "WorkOrderNo/ProductSN", "半自动", "P0");
    Add(list, "M4", "DataStorage数据MES", "FunctionTestCase", "DAT-FT-003", "图表渲染", "报表引擎加载", "打开良率曲线、柏拉图、缺陷饼图", "图表数据与数据库一致", "空数据时显示友好提示", "ECharts-like datasets", "半自动", "P1");
    Add(list, "M4", "DataStorage数据MES", "FunctionTestCase", "DAT-FT-004", "定时自动导出共享文件夹", "共享目录可写", "设置定时任务；等待触发", "Excel自动导出到共享目录", "路径不可写时报警并记录日志", @"\\server\Report", "半自动", "P1");
    Add(list, "M4", "DataStorage数据MES", "FunctionTestCase", "DAT-FT-005", "MES标准JSON上报", "仿真MES在线", "上传工单、检测结果、缺陷、设备状态", "MES接收JSON并返回成功", "超时、HTTP错误进入缓存", "HTTP JSON", "半自动", "P0");
    Add(list, "M4", "DataStorage数据MES", "VersionDiffCase", "DAT-VD-001", "Light仅SQLite简易曲线无MES", "Light版本启动", "检查数据库和报表/MES入口", "仅SQLite与简易良率曲线可用", "MES、柏拉图、自动备份、定时导出禁用", "Demo_Light", "半自动", "P0");
    Add(list, "M4", "DataStorage数据MES", "VersionDiffCase", "DAT-VD-002", "Standard双库完整报表MES", "Standard版本启动", "执行双库、报表、MES、定时导出", "标准版全功能可用", "Web看板禁用", "Demo_Standard", "半自动", "P0");
    Add(list, "M4", "DataStorage数据MES", "VersionDiffCase", "DAT-VD-003", "HighEnd Web远程报表看板", "HighEnd版本启动", "打开内置Web服务并用浏览器访问", "远程报表可查看", "标准版功能全部保留", "Demo_HighEnd", "半自动", "P1");
    Add(list, "M4", "DataStorage数据MES", "SimulationVerifyCase", "DAT-SIM-001", "连续100次虚拟检测入库", "虚拟检测模拟工具可用", "连续生成100次检测数据", "所有字段完整入库", "操作人、缺陷、时间戳、工单、SN无缺项", "100 virtual inspections", "是", "P0");
    Add(list, "M4", "DataStorage数据MES", "SimulationVerifyCase", "DAT-SIM-002", "Excel批次良率完整导出", "100条检测数据存在", "按批次导出报表", "Excel包含批次和良率数据", "文件有效，字段完整", "Batch=SIM-100", "是", "P0");
    Add(list, "M4", "DataStorage数据MES", "SimulationVerifyCase", "DAT-SIM-003", "本地仿真MES接收上报", "仿真MES服务启动", "上传检测结果并读取接收记录", "仿真MES完整接收", "JSON字段校验通过", "SN-MES-001", "是", "P0");
    Add(list, "M4", "DataStorage数据MES", "SimulationVerifyCase", "DAT-EX-001", "数据库故障异常", "MySQL连接可控制", "关闭MySQL或传入错误密码；执行写入", "错误被捕获并记录", "不导致主程序崩溃，可切换SQLite或提示恢复", "Wrong password", "半自动", "P0");
    Add(list, "M4", "DataStorage数据MES", "SimulationVerifyCase", "DAT-EX-002", "备份文件损坏", "存在备份文件", "破坏备份内容；执行恢复", "恢复被拒绝并提示损坏", "原数据库不被覆盖", "Corrupted .bak", "是", "P1");
    Add(list, "M4", "DataStorage数据MES", "SimulationVerifyCase", "DAT-EX-003", "MES长期离线缓存", "MES服务关闭", "连续离线上报24小时或模拟1万条", "缓存稳定增长并可恢复补发", "容量阈值、重试、日志符合配置", "10000 outbox messages", "是", "P1");

    Add(list, "M5", "ToolsCommon稳定工具", "UnitTestCase", "TOOL-UT-001", "看门狗卡死重启", "WatchDogService与InMemoryProcessController可用", "模拟主进程心跳超时；执行CheckOnce", "看门狗Kill并Start主进程", "缓存锁存文件存在，异常被自身捕获", "heartbeat timeout", "是", "P0");
    Add(list, "M5", "ToolsCommon稳定工具", "UnitTestCase", "TOOL-UT-002", "磁盘低容量预警停图", "ConfigurableDiskSpaceProvider可用", "设置freeBytes低于阈值；CheckOnce", "WarningRaised触发且CanWriteNgImage=false", "NG图片写入被拦截", "free=1GB threshold=2GB", "是", "P0");
    Add(list, "M5", "ToolsCommon稳定工具", "UnitTestCase", "TOOL-UT-003", "全故障仿真报警记录完整性", "FaultSimulationService绑定报警和联锁替身", "依次触发PLC断线、相机离线、磁盘满、模型损坏、急停", "每个场景都有报警、联锁、日志", "五类故障均可恢复", "FaultScenarioKind all", "是", "P0");
    Add(list, "M5", "ToolsCommon稳定工具", "FunctionTestCase", "TOOL-FT-001", "看门狗心跳检测缓存保数据", "WatchDog.exe独立运行", "停止主程序心跳；观察重启前cache.lock", "重启前锁存缓存数据", "看门狗不受主程序崩溃牵连", "watchdog.config.json", "半自动", "P0");
    Add(list, "M5", "ToolsCommon稳定工具", "FunctionTestCase", "TOOL-FT-002", "磁盘阈值自定义", "DiskMonitor配置可修改", "设置不同盘符和阈值；触发检查", "阈值生效并写容量日志", "全局状态栏提示低容量", "D:\\ threshold=10GB", "半自动", "P1");
    Add(list, "M5", "ToolsCommon稳定工具", "FunctionTestCase", "TOOL-FT-003", "log4net三级日志分割清理", "GlobalLog已配置", "写Info/Warning/Error；修改过期文件时间；执行清理", "日志按日期滚动并清理过期", "每条日志含操作人、设备编号、时间戳、详情", "RetentionDays=30", "是", "P0");
    Add(list, "M5", "ToolsCommon稳定工具", "FunctionTestCase", "TOOL-FT-004", "FaultSim一键触发全部异常", "FaultSim WinForms启动", "逐个点击Trigger和Recover按钮", "弹窗、蜂鸣、联锁、日志均正常", "恢复后状态还原", "FaultSim panel", "半自动", "P0");
    Add(list, "M5", "ToolsCommon稳定工具", "FunctionTestCase", "TOOL-FT-005", "离线部署脚本/批处理/打包工具", "DeployTools脚本存在", "运行EnvCheck、ExportOfflineNuGet、BuildOfflinePackage", "离线包生成且环境检查有效", "无网络工控机可解压运行", "ToolsCommon_OfflineDemo.zip", "半自动", "P1");
    Add(list, "M5", "ToolsCommon稳定工具", "VersionDiffCase", "TOOL-VD-001", "全版本共用ToolsCommon", "三套Demo可访问ToolsCommon.Core", "Light/Standard/HighEnd分别引用或启动工具", "工具集行为一致", "不因版本裁剪破坏稳定工具", "All demos", "半自动", "P1");
    Add(list, "M5", "ToolsCommon稳定工具", "VersionDiffCase", "TOOL-VD-002", "离线演示包跨环境部署", "准备无网络工控机或干净虚拟机", "解压离线包；运行EnvCheck；启动WatchDog和FaultSim", "离线环境可直接运行", "缺失运行库时提示明确", "No internet", "半自动", "P1");
    Add(list, "M5", "ToolsCommon稳定工具", "SimulationVerifyCase", "TOOL-SIM-001", "PLC断线告警缓存补发", "FaultSim与业务缓存接口绑定", "一键触发PLC断线；产生业务数据；恢复通信", "报警弹出，数据缓存并恢复补发", "补发后缓存清空且无重复", "PlcDisconnected", "半自动", "P0");
    Add(list, "M5", "ToolsCommon稳定工具", "SimulationVerifyCase", "TOOL-SIM-002", "磁盘满溢预警停止NG图片存储", "DiskMonitor低容量模拟", "触发磁盘满；尝试保存NG图片", "提前预警并停止保存", "程序不崩溃，日志完整", "DiskFull", "半自动", "P0");
    Add(list, "M5", "ToolsCommon稳定工具", "SimulationVerifyCase", "TOOL-STAB-001", "7x24小时稳定性压测", "完整Demo闭环可运行", "运行7天持续来料、推理、入库、日志、磁盘监控", "无内存泄漏、无线程死锁", "错误率、CPU、内存、磁盘增长符合阈值", "7x24h", "半自动", "P2");
    Add(list, "M5", "ToolsCommon稳定工具", "SimulationVerifyCase", "TOOL-EX-001", "日志丢失异常", "日志目录可控", "删除/锁定日志目录后写日志", "写入失败被捕获并恢复", "不影响主流程，恢复目录后继续写", "Log folder locked", "半自动", "P1");
    Add(list, "M5", "ToolsCommon稳定工具", "SimulationVerifyCase", "TOOL-EX-002", "看门狗进程崩溃兜底", "WatchDog由任务计划或服务守护", "强制结束WatchDog进程", "外部守护重新拉起或输出部署风险", "系统部署文档明确WatchDog守护策略", "Kill WatchDog", "半自动", "P1");

    Add(list, "SYS", "端到端集成", "IntegrationTestCase", "E2E-INT-001", "完整产线闭环流程", "虚拟PLC、虚拟相机、AI模型、数据库、MES、ToolsCommon均就绪", "虚拟PLC来料；虚拟相机取图；AI检测；账号操作；入库报表；MES上报；触发故障工具", "全链路闭环完成", "每个模块日志、状态、数据均可追溯", "SN=E2E-001", "半自动", "P0");
    Add(list, "SYS", "端到端集成", "IntegrationTestCase", "E2E-INT-002", "PLC断线+MES离线+磁盘不足叠加", "标准版闭环运行中", "同时停止Modbus、停止MES、设置磁盘低容量", "多重故障分别报警并进入降级策略", "不崩溃，不丢数据，恢复后补发", "MultiFault", "半自动", "P0");
    Add(list, "SYS", "端到端集成", "IntegrationTestCase", "E2E-INT-003", "单产品SN反向追溯", "已完成一次NG检测并上报MES", "输入产品SN查询PLC信号、视觉原图、操作人、报警、MES日志", "返回完整追溯链", "满足IATF16949追溯要求", "SN-TRACE-001", "半自动", "P0");
    Add(list, "SYS", "端到端集成", "IntegrationTestCase", "E2E-INT-004", "Light精简版全流程闭环", "Demo_Light启动", "单Modbus虚拟PLC来料；基础YOLO；SQLite入库；查看结果", "精简闭环通过", "禁用功能不可见", "Demo_Light", "半自动", "P0");
    Add(list, "SYS", "端到端集成", "IntegrationTestCase", "E2E-INT-005", "Standard完整商用全链路", "Demo_Standard启动", "双协议多站点；OCR测量；MySQL；报表；MES；报警", "商用功能全部可用", "无高端扩展入口", "Demo_Standard", "半自动", "P0");
    Add(list, "SYS", "端到端集成", "IntegrationTestCase", "E2E-INT-006", "HighEnd Web看板+OPC UA扩展", "Demo_HighEnd启动", "打开4K大屏、Web报表、IoT预留、3D接口", "高端扩展入口可用", "标准版功能全部继承", "Demo_HighEnd", "半自动", "P1");
    Add(list, "SYS", "端到端集成", "IntegrationTestCase", "E2E-INT-007", "笔记本零硬件离线验收", "无实体PLC/相机/MES", "启动虚拟PLC、虚拟相机、本地仿真MES、FaultSim", "离线闭环跑通", "不依赖现场硬件即可演示", "Laptop offline", "半自动", "P0");
    Add(list, "SYS", "端到端集成", "IntegrationTestCase", "E2E-INT-008", "主解决方案全量构建与测试", "源码完整", "执行Release构建；运行关键单元测试项目", "构建和测试通过", "0错误，关键用例全部通过", "VisionPLC.Fusion.sln", "是", "P0");

    Add(list, "SYS", "离线仿真验收", "SimulationVerifyCase", "SIM-ACC-001", "PLC仿真验收", "Modbus Slave或内置虚拟PLC可用", "联动来料、结果回写、急停联锁", "PLC仿真闭环通过", "来料、急停、断线恢复均符合标准", "Modbus Slave 502", "半自动", "P0");
    Add(list, "SYS", "离线仿真验收", "SimulationVerifyCase", "SIM-ACC-002", "视觉仿真验收", "虚拟相机图集和ONNX模型存在", "循环图片、推理、切换模型", "视觉仿真闭环通过", "OK/NG识别、阈值、热加载均有效", "SimResource;Models/Onnx", "半自动", "P0");
    Add(list, "SYS", "离线仿真验收", "SimulationVerifyCase", "SIM-ACC-003", "权限报警仿真", "Module3界面启动", "多账号隔离；触发相机离线报警；复位查询历史", "权限和报警验收通过", "越权拦截、弹窗、蜂鸣、历史留存完整", "三账号;CameraOffline", "半自动", "P0");
    Add(list, "SYS", "离线仿真验收", "SimulationVerifyCase", "SIM-ACC-004", "数据MES仿真", "DataStorage和仿真MES可用", "连续100次检测入库；导出Excel；MES接收", "数据MES验收通过", "字段完整、Excel有效、MES接收完整", "100 records;MES local", "是", "P0");
    Add(list, "SYS", "离线仿真验收", "SimulationVerifyCase", "SIM-ACC-005", "稳定性工具仿真", "ToolsCommon发布包可用", "PLC断线缓存补发；磁盘满溢停图", "稳定工具验收通过", "报警、缓存、停图、日志均完整", "FaultSim;DiskMonitor", "半自动", "P0");

    return list;
}

static List<VersionRow> BuildVersionMatrix()
{
    return new List<VersionRow>
    {
        new("PLC协议", "仅单Modbus虚拟PLC", "Modbus TCP + Siemens S7 双协议", "标准版全部PLC能力 + OPC UA/MQTT预留", "Light无S7/多站点/IoT；Standard无高端转发；HighEnd开放预留"),
        new("PLC站点", "单站点", "多站点、寄存器偏移、独立缓存", "多站点集中监控", "按站点配置和UI入口校验"),
        new("断线缓存补发", "演示级或简化缓存", "完整内存缓存、本地持久化、恢复补发", "复用标准版并大屏展示", "断线、重启、恢复均需测试"),
        new("视觉检测", "基础虚拟相机+YOLO", "YOLO+OCR+尺寸测量+归档", "标准版全部+HALCON+3D点云", "禁用功能必须屏蔽"),
        new("图像归档", "基础保存", "OK/NG归档、NG存储、自动清理", "标准版全部+高级可视化", "磁盘不足时统一停图"),
        new("权限体系", "简易单账号", "三级RBAC+审计+独立报警页", "标准版全部+远程报警推送", "Light不得暴露账号管理和RBAC"),
        new("报警体系", "基础报警栏", "三级报警、蜂鸣、查询、Excel导出", "大屏置顶报警和远程接口", "急停报警必须联锁"),
        new("数据库", "SQLite本地存储", "SQLite/MySQL一键切换", "标准版全部+Web报表看板", "Light无MySQL切换入口"),
        new("报表", "简易良率曲线", "良率曲线、饼图、柱图、柏拉图、Excel", "Web远程报表", "Light无柏拉图/定时导出"),
        new("MES", "禁用", "HTTP JSON上报、离线缓存补发", "标准版全部+远程看板联动", "Light无MES配置入口"),
        new("稳定工具", "共用ToolsCommon", "共用ToolsCommon", "共用ToolsCommon", "三版本均验证WatchDog/DiskMonitor/Log/FaultSim"),
        new("部署", "轻量离线演示包", "完整商用部署包", "高端WPF/Web/IoT部署包", "离线包需无网络解压运行")
    };
}

static void Add(List<TestCase> list, string moduleNo, string moduleName, string category, string id, string scenario, string precondition, string steps, string expected, string acceptance, string data, string automated, string priority)
    => list.Add(new TestCase(moduleNo, moduleName, category, id, scenario, precondition, steps, expected, acceptance, data, automated, priority));

static void WriteCaseIndexes(List<TestCase> cases)
{
    var dirs = new Dictionary<string, string>
    {
        ["UnitTestCase"] = "UnitTestCase",
        ["FunctionTestCase"] = "FunctionTestCase",
        ["IntegrationTestCase"] = "IntegrationTestCase",
        ["SimulationVerifyCase"] = "SimulationVerifyCase",
        ["VersionDiffCase"] = "VersionDiffCase"
    };

    foreach (var (category, dir) in dirs)
    {
        var path = Path.Combine(@"D:\work\VisionPLC Fusion\Code\SystemTest", dir, "README.md");
        var rows = cases.Where(x => x.Category == category).OrderBy(x => x.Id).ToList();
        var sb = new StringBuilder();
        sb.AppendLine($"# {category}");
        sb.AppendLine();
        sb.AppendLine($"用例数量：{rows.Count}");
        sb.AppendLine();
        sb.AppendLine("| 用例ID | 模块 | 测试场景 | 优先级 | 自动化 |");
        sb.AppendLine("| --- | --- | --- | --- | --- |");
        foreach (var row in rows)
        {
            sb.AppendLine($"| {row.Id} | {row.ModuleName} | {row.Scenario} | {row.Priority} | {row.Automated} |");
        }
        File.WriteAllText(path, sb.ToString(), new UTF8Encoding(false));
    }
}

static void WriteMarkdown(string path, List<TestCase> cases, List<VersionRow> versionMatrix)
{
    var sb = new StringBuilder();
    sb.AppendLine("# VisionPLC Fusion 系统整体测试方案");
    sb.AppendLine();
    sb.AppendLine("## 1. 测试范围");
    sb.AppendLine();
    sb.AppendLine("覆盖模块1 PLC通信联动、模块2 VisionEngine视觉、模块3 UI权限报警审计、模块4 DataStorage数据MES、模块5 ToolsCommon稳定工具，以及端到端集成、版本差异和离线仿真验收。");
    sb.AppendLine();
    sb.AppendLine("## 2. 测试环境");
    sb.AppendLine();
    sb.AppendLine("| 项 | 标准 |");
    sb.AppendLine("| --- | --- |");
    sb.AppendLine("| 操作系统 | Windows 10/11 x64，管理员权限 |");
    sb.AppendLine("| 开发框架 | .NET 8，WinForms/WPF/xUnit |");
    sb.AppendLine("| 数据库 | MySQL 8.0；SQLite仅用于指定版本或离线缓存 |");
    sb.AppendLine("| 仿真资源 | Modbus Slave或内置虚拟PLC、虚拟相机图集、ONNX模型、仿真MES服务 |");
    sb.AppendLine("| 根目录 | D:\\work\\VisionPLC Fusion\\Code |");
    sb.AppendLine();
    sb.AppendLine("## 3. 测试优先级");
    sb.AppendLine();
    sb.AppendLine("- P0：阻断交付的核心闭环、数据不丢失、安全联锁、权限越权、版本裁剪边界。");
    sb.AppendLine("- P1：重要功能、兼容性、部署、异常恢复和演示稳定性。");
    sb.AppendLine("- P2：长稳压测、性能观察和非阻断增强场景。");
    sb.AppendLine();
    sb.AppendLine("## 4. 自动化覆盖范围");
    sb.AppendLine();
    sb.AppendLine("| 类型 | 数量 | 说明 |");
    sb.AppendLine("| --- | ---: | --- |");
    foreach (var group in cases.GroupBy(x => x.Category).OrderBy(x => x.Key))
    {
        sb.AppendLine($"| {group.Key} | {group.Count()} | 自动化标记为“是”的用例 {group.Count(x => x.Automated == "是")} 条 |");
    }
    sb.AppendLine();
    sb.AppendLine("## 5. 验收通过率标准");
    sb.AppendLine();
    sb.AppendLine("- P0 用例必须 100% 通过。");
    sb.AppendLine("- P1 用例通过率不低于 95%，失败项必须有缺陷单和复测计划。");
    sb.AppendLine("- P2 用例允许作为长稳观察项，但不得存在会导致主流程崩溃或数据丢失的问题。");
    sb.AppendLine("- 三套版本差异裁剪项必须逐条通过，低配版本不得暴露禁用入口。");
    sb.AppendLine("- 离线仿真验收五大类必须在无实体PLC、无实体相机、无外部MES时跑通。");
    sb.AppendLine();
    sb.AppendLine("## 6. 开发优先级与集成顺序");
    sb.AppendLine();
    sb.AppendLine("按 PLC -> 视觉 -> UI权限报警 -> 数据MES -> 稳定工具 的顺序分阶段执行，再执行端到端闭环和版本差异矩阵。");
    sb.AppendLine();
    sb.AppendLine("## 7. 离线仿真测试操作指南");
    sb.AppendLine();
    sb.AppendLine("1. 启动虚拟PLC或Modbus Slave，加载点位表。");
    sb.AppendLine("2. 启动虚拟相机，加载OK/NG图集和ONNX模型。");
    sb.AppendLine("3. 使用操作工、技术员、管理员账号分别执行权限边界验证。");
    sb.AppendLine("4. 启动DataStorage和本地仿真MES，连续生成100次检测数据。");
    sb.AppendLine("5. 启动ToolsCommon FaultSim，依次触发PLC断线、磁盘满溢、相机离线、模型损坏和急停。");
    sb.AppendLine("6. 按产品SN反向追溯PLC信号、视觉原图、操作人、报警记录、MES上报日志。");
    sb.AppendLine();
    sb.AppendLine("## 8. 版本功能差异矩阵");
    sb.AppendLine();
    sb.AppendLine("| 功能域 | Demo_Light | Demo_Standard | Demo_HighEnd | 验收边界 |");
    sb.AppendLine("| --- | --- | --- | --- | --- |");
    foreach (var row in versionMatrix)
    {
        sb.AppendLine($"| {row.Feature} | {row.Light} | {row.Standard} | {row.HighEnd} | {row.Acceptance} |");
    }
    sb.AppendLine();
    sb.AppendLine("## 9. 模块用例统计");
    sb.AppendLine();
    sb.AppendLine("| 模块 | 单元 | 功能 | 集成 | 仿真 | 版本 | 合计 |");
    sb.AppendLine("| --- | ---: | ---: | ---: | ---: | ---: | ---: |");
    foreach (var group in cases.GroupBy(x => x.ModuleName).OrderBy(x => x.Key))
    {
        sb.AppendLine($"| {group.Key} | {group.Count(x => x.Category == "UnitTestCase")} | {group.Count(x => x.Category == "FunctionTestCase")} | {group.Count(x => x.Category == "IntegrationTestCase")} | {group.Count(x => x.Category == "SimulationVerifyCase")} | {group.Count(x => x.Category == "VersionDiffCase")} | {group.Count()} |");
    }
    sb.AppendLine();
    sb.AppendLine("## 10. 完整测试用例清单");
    sb.AppendLine();
    sb.AppendLine("| 用例ID | 模块 | 分类 | 测试场景 | 验收标准 | 测试数据 | 自动化 | 优先级 |");
    sb.AppendLine("| --- | --- | --- | --- | --- | --- | --- | --- |");
    foreach (var item in cases.OrderBy(x => x.Id))
    {
        sb.AppendLine($"| {item.Id} | {item.ModuleName} | {item.Category} | {item.Scenario} | {item.Acceptance} | {item.TestData} | {item.Automated} | {item.Priority} |");
    }
    sb.AppendLine();
    sb.AppendLine("## 11. 文档对齐自检");
    sb.AppendLine();
    sb.AppendLine("- 已对齐模块1 PLC通信联动详细设计、分阶段试运行手册和整机联调报告。");
    sb.AppendLine("- 已对齐模块2 VisionEngine API、版本差异和部署使用手册。");
    sb.AppendLine("- 已对齐模块3 UIAuthAlarm交付说明和自动化测试报告。");
    sb.AppendLine("- 已对齐模块4 DataStorage数据库设计、MES调试、版本切换、仿真校验和单元测试报告。");
    sb.AppendLine("- 已对齐模块5 ToolsCommon调用说明、参数配置、售前演示、离线部署、测试报告和仿真校验日志。");
    sb.AppendLine();
    sb.AppendLine("## 12. 交付物");
    sb.AppendLine();
    sb.AppendLine("- `VisionPLC_Fusion_系统全套测试用例.xlsx`：多Sheet标准化Excel测试用例表。");
    sb.AppendLine("- `系统整体测试方案.md`：本测试方案。");
    sb.AppendLine("- `VisionPLC_Fusion_SystemTest_交付归档包.zip`：测试方案、Excel、SystemTest分层目录归档。");

    File.WriteAllText(path, sb.ToString(), new UTF8Encoding(false));
}

static void WriteWorkbook(string path, List<TestCase> cases, List<VersionRow> versionMatrix)
{
    if (File.Exists(path))
    {
        File.Delete(path);
    }

    var sheets = new List<(string Name, List<List<string>> Rows)>
    {
        ("总览", BuildOverviewRows(cases)),
        ("模块1_PLC", BuildCaseRows(cases.Where(x => x.ModuleNo == "M1"))),
        ("模块2_视觉", BuildCaseRows(cases.Where(x => x.ModuleNo == "M2"))),
        ("模块3_UI权限报警", BuildCaseRows(cases.Where(x => x.ModuleNo == "M3"))),
        ("模块4_数据MES", BuildCaseRows(cases.Where(x => x.ModuleNo == "M4"))),
        ("模块5_稳定工具", BuildCaseRows(cases.Where(x => x.ModuleNo == "M5"))),
        ("端到端集成", BuildCaseRows(cases.Where(x => x.Category == "IntegrationTestCase"))),
        ("版本差异矩阵", BuildVersionRows(versionMatrix)),
        ("离线仿真验收", BuildCaseRows(cases.Where(x => x.ModuleName == "离线仿真验收" || x.Category == "SimulationVerifyCase")))
    };

    using var archive = ZipFile.Open(path, ZipArchiveMode.Create);
    AddEntry(archive, "[Content_Types].xml", ContentTypesXml(sheets.Count));
    AddEntry(archive, "_rels/.rels", RootRelsXml());
    AddEntry(archive, "xl/workbook.xml", WorkbookXml(sheets));
    AddEntry(archive, "xl/_rels/workbook.xml.rels", WorkbookRelsXml(sheets.Count));
    AddEntry(archive, "xl/styles.xml", StylesXml());

    for (var i = 0; i < sheets.Count; i++)
    {
        AddEntry(archive, $"xl/worksheets/sheet{i + 1}.xml", WorksheetXml(sheets[i].Rows));
    }
}

static List<List<string>> BuildOverviewRows(List<TestCase> cases)
{
    var rows = new List<List<string>>
    {
        new() { "项目", "数量/说明" },
        new() { "测试用例总数", cases.Count.ToString() },
        new() { "P0用例数", cases.Count(x => x.Priority == "P0").ToString() },
        new() { "自动化用例数", cases.Count(x => x.Automated == "是").ToString() },
        new() { "半自动用例数", cases.Count(x => x.Automated == "半自动").ToString() },
        new() { "测试范围", "模块1~模块5、端到端集成、版本差异、离线仿真验收" },
        new() { "输出路径", @"D:\work\VisionPLC Fusion\Code\docs\10_系统全套测试用例" }
    };

    rows.Add(new List<string>());
    rows.Add(new List<string> { "模块", "单元", "功能", "集成", "仿真", "版本", "合计" });
    foreach (var group in cases.GroupBy(x => x.ModuleName).OrderBy(x => x.Key))
    {
        rows.Add(new List<string>
        {
            group.Key,
            group.Count(x => x.Category == "UnitTestCase").ToString(),
            group.Count(x => x.Category == "FunctionTestCase").ToString(),
            group.Count(x => x.Category == "IntegrationTestCase").ToString(),
            group.Count(x => x.Category == "SimulationVerifyCase").ToString(),
            group.Count(x => x.Category == "VersionDiffCase").ToString(),
            group.Count().ToString()
        });
    }

    return rows;
}

static List<List<string>> BuildCaseRows(IEnumerable<TestCase> source)
{
    var rows = new List<List<string>>
    {
        new() { "用例ID", "模块", "用例分类", "测试场景", "前置条件", "操作步骤", "预期结果", "验收标准", "测试数据", "是否自动化执行", "优先级" }
    };

    rows.AddRange(source.OrderBy(x => x.Id).Select(x => new List<string>
    {
        x.Id, x.ModuleName, x.Category, x.Scenario, x.Precondition, x.Steps, x.Expected, x.Acceptance, x.TestData, x.Automated, x.Priority
    }));

    return rows;
}

static List<List<string>> BuildVersionRows(IEnumerable<VersionRow> versionMatrix)
{
    var rows = new List<List<string>>
    {
        new() { "功能域", "Demo_Light", "Demo_Standard", "Demo_HighEnd", "验收边界" }
    };
    rows.AddRange(versionMatrix.Select(x => new List<string> { x.Feature, x.Light, x.Standard, x.HighEnd, x.Acceptance }));
    return rows;
}

static void AddEntry(ZipArchive archive, string name, string content)
{
    var entry = archive.CreateEntry(name, CompressionLevel.Optimal);
    using var stream = entry.Open();
    using var writer = new StreamWriter(stream, new UTF8Encoding(false));
    writer.Write(content);
}

static string ContentTypesXml(int sheetCount)
{
    var sb = new StringBuilder();
    sb.Append("""<?xml version="1.0" encoding="UTF-8" standalone="yes"?>""");
    sb.Append("""<Types xmlns="http://schemas.openxmlformats.org/package/2006/content-types">""");
    sb.Append("""<Default Extension="rels" ContentType="application/vnd.openxmlformats-package.relationships+xml"/>""");
    sb.Append("""<Default Extension="xml" ContentType="application/xml"/>""");
    sb.Append("""<Override PartName="/xl/workbook.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml"/>""");
    sb.Append("""<Override PartName="/xl/styles.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.styles+xml"/>""");
    for (var i = 1; i <= sheetCount; i++)
    {
        sb.Append($"""<Override PartName="/xl/worksheets/sheet{i}.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml"/>""");
    }
    sb.Append("</Types>");
    return sb.ToString();
}

static string RootRelsXml()
    => """<?xml version="1.0" encoding="UTF-8" standalone="yes"?><Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships"><Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument" Target="xl/workbook.xml"/></Relationships>""";

static string WorkbookXml(List<(string Name, List<List<string>> Rows)> sheets)
{
    var sb = new StringBuilder();
    sb.Append("""<?xml version="1.0" encoding="UTF-8" standalone="yes"?>""");
    sb.Append("""<workbook xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main" xmlns:r="http://schemas.openxmlformats.org/officeDocument/2006/relationships"><sheets>""");
    for (var i = 0; i < sheets.Count; i++)
    {
        sb.Append($"""<sheet name="{Xml(sheets[i].Name)}" sheetId="{i + 1}" r:id="rId{i + 1}"/>""");
    }
    sb.Append("</sheets></workbook>");
    return sb.ToString();
}

static string WorkbookRelsXml(int sheetCount)
{
    var sb = new StringBuilder();
    sb.Append("""<?xml version="1.0" encoding="UTF-8" standalone="yes"?><Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships">""");
    for (var i = 1; i <= sheetCount; i++)
    {
        sb.Append($"""<Relationship Id="rId{i}" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet" Target="worksheets/sheet{i}.xml"/>""");
    }
    sb.Append($"""<Relationship Id="rId{sheetCount + 1}" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/styles" Target="styles.xml"/>""");
    sb.Append("</Relationships>");
    return sb.ToString();
}

static string StylesXml()
    => """<?xml version="1.0" encoding="UTF-8" standalone="yes"?><styleSheet xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main"><fonts count="2"><font><sz val="11"/><name val="Microsoft YaHei UI"/></font><font><b/><sz val="11"/><name val="Microsoft YaHei UI"/></font></fonts><fills count="2"><fill><patternFill patternType="none"/></fill><fill><patternFill patternType="gray125"/></fill></fills><borders count="1"><border><left/><right/><top/><bottom/><diagonal/></border></borders><cellStyleXfs count="1"><xf numFmtId="0" fontId="0" fillId="0" borderId="0"/></cellStyleXfs><cellXfs count="2"><xf numFmtId="0" fontId="0" fillId="0" borderId="0" xfId="0"/><xf numFmtId="0" fontId="1" fillId="0" borderId="0" xfId="0"/></cellXfs><cellStyles count="1"><cellStyle name="Normal" xfId="0" builtinId="0"/></cellStyles></styleSheet>""";

static string WorksheetXml(List<List<string>> rows)
{
    var sb = new StringBuilder();
    sb.Append("""<?xml version="1.0" encoding="UTF-8" standalone="yes"?>""");
    sb.Append("""<worksheet xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main"><sheetViews><sheetView workbookViewId="0"/></sheetViews><sheetData>""");
    for (var r = 0; r < rows.Count; r++)
    {
        sb.Append($"""<row r="{r + 1}">""");
        for (var c = 0; c < rows[r].Count; c++)
        {
            var style = r == 0 ? " s=\"1\"" : "";
            sb.Append($"""<c r="{ColumnName(c + 1)}{r + 1}" t="inlineStr"{style}><is><t>{Xml(rows[r][c])}</t></is></c>""");
        }
        sb.Append("</row>");
    }
    sb.Append("</sheetData></worksheet>");
    return sb.ToString();
}

static string ColumnName(int index)
{
    var name = "";
    while (index > 0)
    {
        index--;
        name = (char)('A' + index % 26) + name;
        index /= 26;
    }
    return name;
}

static string Xml(string value) => SecurityElement.Escape(value) ?? "";

static void WriteArchive(string archivePath, string outputDir, string systemTestDir)
{
    if (File.Exists(archivePath))
    {
        File.Delete(archivePath);
    }

    using var archive = ZipFile.Open(archivePath, ZipArchiveMode.Create);
    foreach (var file in Directory.EnumerateFiles(outputDir, "*", SearchOption.TopDirectoryOnly)
                 .Where(x => !string.Equals(x, archivePath, StringComparison.OrdinalIgnoreCase)))
    {
        archive.CreateEntryFromFile(file, "docs/10_系统全套测试用例/" + Path.GetFileName(file));
    }

    foreach (var file in Directory.EnumerateFiles(systemTestDir, "*", SearchOption.AllDirectories)
                 .Where(x => !x.Contains(@"\bin\", StringComparison.OrdinalIgnoreCase) && !x.Contains(@"\obj\", StringComparison.OrdinalIgnoreCase)))
    {
        archive.CreateEntryFromFile(file, "SystemTest/" + Path.GetRelativePath(systemTestDir, file).Replace('\\', '/'));
    }
}

public sealed record TestCase(
    string ModuleNo,
    string ModuleName,
    string Category,
    string Id,
    string Scenario,
    string Precondition,
    string Steps,
    string Expected,
    string Acceptance,
    string TestData,
    string Automated,
    string Priority);

public sealed record VersionRow(string Feature, string Light, string Standard, string HighEnd, string Acceptance);

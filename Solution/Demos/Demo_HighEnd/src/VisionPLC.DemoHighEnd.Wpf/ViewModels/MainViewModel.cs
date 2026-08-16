using System.Collections.ObjectModel;
using System.Windows.Input;
using VisionPLC.CommonCore.BusinessCommon;
using VisionPLC.CommonCore.Drivers.IoTDriver;
using VisionPLC.CommonCore.Tools;
using VisionPLC.DemoHighEnd.Wpf.Mvvm;
using VisionPLC.DemoHighEnd.Wpf.Services;
using VisionPLC.DemoStandard.Core;

namespace VisionPLC.DemoHighEnd.Wpf.ViewModels;

/// <summary>
/// 高端版主界面 ViewModel，业务逻辑复用 Demo_Standard.Core。
/// </summary>
internal sealed class MainViewModel : ObservableObject
{
    private readonly StandardPermissionService _permissionService;
    private readonly StandardAlarmService _alarmService = new();
    private readonly RecipeManagementService _recipeService = new();
    private readonly ParetoReportService _paretoService = new();
    private readonly StandardFaultSimulationService _faultService = new();
    private readonly StandardPlcCommunicationService _plcStationService = new();
    private readonly StandardVirtualSimulationService _simulationService = new();
    private readonly HighEndIotGateway _iotGateway = new(new NullIoTDriver());
    private readonly Halcon3DVisionAdapter _advancedVision = new();
    private readonly RobotLinkAdapter _robotLink = new();
    private readonly WebReportDashboardService _webDashboard = new();
    private readonly PlatformCompatibilityService _platformCompatibility = new();
    private string _selectedAccount = "admin";
    private string _currentUserText = "未登录";
    private string _systemStatus = "高端版 WPF MVVM 初始化完成";
    private string _webDashboardUrl = string.Empty;

    public MainViewModel()
    {
        _permissionService = new StandardPermissionService(new AccountInitializer().CreateDefaultAccounts());
        LoginCommand = new RelayCommand(_ => LoginAsync());
        RefreshDashboardCommand = new RelayCommand(_ => RefreshDashboardAsync());
        ConnectIotCommand = new RelayCommand(_ => ConnectIotAsync());
        OpenWebDashboardCommand = new RelayCommand(_ => OpenWebDashboardAsync());
        RobotHandshakeCommand = new RelayCommand(_ => RobotHandshakeAsync());
        StartSimulationCommand = new RelayCommand(_ => StartSimulationAsync());
        StartFaultCommand = new RelayCommand(_ => StartFaultAsync());
        StopFaultCommand = new RelayCommand(_ => StopFaultAsync());

        InitializeHighEndData();
    }

    public ObservableCollection<string> AccountOptions { get; } = ["operator", "technician", "admin"];

    public ObservableCollection<DashboardMetric> DashboardMetrics { get; } = [];

    public ObservableCollection<CameraTile> CameraTiles { get; } = [];

    public ObservableCollection<DeviceStatusItem> DeviceStatuses { get; } = [];

    public ObservableCollection<string> ReportItems { get; } = [];

    public ObservableCollection<string> AlarmItems { get; } = [];

    public ObservableCollection<string> ThreeDSceneItems { get; } = [];

    public ObservableCollection<string> IoTItems { get; } = [];

    public ObservableCollection<string> IoTConfigItems { get; } = [];

    public ICommand LoginCommand { get; }

    public ICommand RefreshDashboardCommand { get; }

    public ICommand ConnectIotCommand { get; }

    public ICommand OpenWebDashboardCommand { get; }

    public ICommand RobotHandshakeCommand { get; }

    public ICommand StartSimulationCommand { get; }

    public ICommand StartFaultCommand { get; }

    public ICommand StopFaultCommand { get; }

    public string SelectedAccount
    {
        get => _selectedAccount;
        set => SetProperty(ref _selectedAccount, value);
    }

    public string CurrentUserText
    {
        get => _currentUserText;
        private set => SetProperty(ref _currentUserText, value);
    }

    public string SystemStatus
    {
        get => _systemStatus;
        private set => SetProperty(ref _systemStatus, value);
    }

    public string WebDashboardUrl
    {
        get => _webDashboardUrl;
        private set => SetProperty(ref _webDashboardUrl, value);
    }

    private void InitializeHighEndData()
    {
        DashboardMetrics.Add(new DashboardMetric("今日产量", "1280", "pcs"));
        DashboardMetrics.Add(new DashboardMetric("综合良率", "98.72", "%"));
        DashboardMetrics.Add(new DashboardMetric("设备稼动率", "92.30", "%"));
        DashboardMetrics.Add(new DashboardMetric("当前节拍", "820", "ms"));

        CameraTiles.Add(new CameraTile("相机 1", "SMT 顶视", "OK", "2D YOLO + OCR"));
        CameraTiles.Add(new CameraTile("相机 2", "侧边检测", "OK", "尺寸测量"));
        CameraTiles.Add(new CameraTile("相机 3", "3D 深度", "预留", "HALCON/点云"));
        CameraTiles.Add(new CameraTile("相机 4", "复检工位", "OK", "多相机同步"));

        DeviceStatuses.Add(new DeviceStatusItem("PLC-进料站", "Modbus TCP", "在线"));
        DeviceStatuses.Add(new DeviceStatusItem("PLC-下料站", "Siemens S7", "在线"));
        DeviceStatuses.Add(new DeviceStatusItem("机器人", "TCP/IP", "待握手"));
        DeviceStatuses.Add(new DeviceStatusItem("IoT 网关", "OPC UA/MQTT", "未连接"));

        _recipeService.Save(new StandardRecipe("R-HIGH-4K", "HIGH-SMT", "4K大屏演示产品", "Models\\highend.onnx", 0.62f, 10, 11, true));
        foreach (var item in _paretoService.Build(["划伤", "脏污", "划伤", "尺寸超差", "缺角", "划伤"]))
        {
            ReportItems.Add($"{item.DefectName}：{item.Count} 次，占比 {item.Ratio:P2}");
        }

        ThreeDSceneItems.Add("产线 3D 模拟视图预留：上料位、检测位、剔除位、机器人位");
        ThreeDSceneItems.Add(_advancedVision.GetReservationStatus());
        IoTItems.Add($"系统兼容模式：{_platformCompatibility.Detect()}");
        IoTConfigItems.Add("OPC UA telemetry forwarding: reserved only, waiting for ServerUrl, NodeId and sampling interval.");
        IoTConfigItems.Add("MQTT telemetry forwarding: reserved only, waiting for Broker, Topic, QoS and credential configuration.");
        IoTConfigItems.Add("PLC data source: reuse Demo_Standard Modbus TCP + Siemens S7 multi-station communication service.");
        WebDashboardUrl = _webDashboard.BuildLocalEntryUrl();
        _ = InitializePlcStationsAsync();
    }

    private async Task LoginAsync()
    {
        var result = _permissionService.Login(SelectedAccount);
        CurrentUserText = result.User is null ? result.Message : $"{result.User.DisplayName} / {result.User.Role}";
        SystemStatus = result.Message;
        await Task.CompletedTask;
    }

    private async Task RefreshDashboardAsync()
    {
        var alarm = _alarmService.Raise("HE-ALM-4K-001", AlarmLevel.Info, "4K 大屏刷新完成", "Dashboard");
        AlarmItems.Insert(0, $"{alarm.Code} [{alarm.Level}] {alarm.Message}");
        DashboardMetrics[0] = DashboardMetrics[0] with { Value = (1280 + DateTime.Now.Second).ToString() };
        SystemStatus = "4K 大屏数据已刷新";
        await Task.CompletedTask;
    }

    private async Task ConnectIotAsync()
    {
        var status = await _iotGateway.ConnectPreviewAsync();
        IoTItems.Insert(0, status);
        UpdateDeviceStatus("IoT 网关", "已连接");
        SystemStatus = status;
    }

    private async Task OpenWebDashboardAsync()
    {
        WebDashboardUrl = _webDashboard.BuildLocalEntryUrl();
        ReportItems.Insert(0, $"远程报表访问入口：{WebDashboardUrl}");
        SystemStatus = "Web 报表看板入口已生成";
        await Task.CompletedTask;
    }

    private async Task RobotHandshakeAsync()
    {
        var message = await _robotLink.HandshakeAsync();
        UpdateDeviceStatus("机器人", "已握手");
        ThreeDSceneItems.Insert(0, message);
        SystemStatus = message;
    }

    private async Task StartSimulationAsync()
    {
        var result = await _simulationService.RunOneCycleAsync("HIGH");
        UpdateDeviceStatus("PLC-进料站", "虚拟仿真运行中");
        if (CameraTiles.Count > 0)
        {
            CameraTiles[0] = CameraTiles[0] with { Status = result.IsOk ? "OK" : "NG" };
        }

        ThreeDSceneItems.Insert(0, $"{result.TraceId} 虚拟 PLC + 虚拟相机仿真完成，Camera={result.CameraSource}，Result={(result.IsOk ? "OK" : "NG")}，OCR={result.OcrText}");
        SystemStatus = "高端版零硬件仿真已完成";
    }

    private async Task StartFaultAsync()
    {
        await _faultService.StartAsync(new FaultScenario("HE-FAULT-3D", "3D 相机深度图中断", TimeSpan.FromMinutes(10)));
        ThreeDSceneItems.Insert(0, "故障仿真启动：3D 相机深度图中断");
        SystemStatus = "高端版故障仿真已启动";
    }

    private async Task StopFaultAsync()
    {
        await _faultService.StopAsync("HE-FAULT-3D");
        ThreeDSceneItems.Insert(0, "故障仿真停止：3D 相机深度图恢复");
        SystemStatus = "高端版故障仿真已停止";
    }

    private async Task InitializePlcStationsAsync()
    {
        await _plcStationService.RegisterInMemoryStationAsync(new PlcStationConfig("PLC-进料站", VisionPLC.CommonCore.Drivers.PlcDriver.PlcProtocol.ModbusTcp, "127.0.0.1", 502, 1));
        await _plcStationService.RegisterInMemoryStationAsync(new PlcStationConfig("PLC-下料站", VisionPLC.CommonCore.Drivers.PlcDriver.PlcProtocol.SiemensS7, "127.0.0.1", 102, 2));
    }

    private void UpdateDeviceStatus(string deviceName, string status)
    {
        var item = DeviceStatuses.FirstOrDefault(x => x.Name == deviceName);
        if (item is null)
        {
            return;
        }

        var index = DeviceStatuses.IndexOf(item);
        DeviceStatuses[index] = item with { Status = status };
    }
}

/// <summary>
/// 4K 大屏指标。
/// </summary>
internal sealed record DashboardMetric(string Name, string Value, string Unit);

/// <summary>
/// 多相机同步展示卡片。
/// </summary>
internal sealed record CameraTile(string Name, string Position, string Status, string Algorithm);

/// <summary>
/// 集中监控设备状态。
/// </summary>
internal sealed record DeviceStatusItem(string Name, string Protocol, string Status);

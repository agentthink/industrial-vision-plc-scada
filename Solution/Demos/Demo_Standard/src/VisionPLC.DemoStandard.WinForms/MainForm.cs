using System.Net;
using VisionPLC.CommonCore.BusinessCommon;
using VisionPLC.CommonCore.DataStorage;
using VisionPLC.CommonCore.Tools;
using VisionPLC.DemoStandard.Core;
using ToolsFaultEvent = ToolsCommon.Core.FaultSim.SharedFaultEvent;
using ToolsFaultEventBus = ToolsCommon.Core.FaultSim.SharedFaultEventBus;
using ToolsHeartbeatClient = ToolsCommon.Core.WatchDog.HeartbeatClient;

namespace VisionPLC.DemoStandard.WinForms;

/// <summary>
/// 商用标准版 WinForms 主窗体，承载四层架构完整业务页面。
/// </summary>
internal sealed class MainForm : Form
{
    private readonly AccountInitializer _accountInitializer = new();
    private readonly StandardAlarmService _alarmService = new();
    private readonly RecipeManagementService _recipeService = new();
    private readonly ParetoReportService _paretoService = new();
    private readonly StandardFaultSimulationService _faultService = new();
    private readonly StandardPlcCommunicationService _plcService = new();
    private readonly StandardVirtualSimulationService _simulationService = new();
    private readonly InMemoryAuditWriter _auditWriter = new();
    private readonly ToolsFaultEventBus _externalFaultBus = new();
    private readonly HashSet<string> _handledExternalFaultIds = new(StringComparer.OrdinalIgnoreCase);
    private readonly System.Windows.Forms.Timer _externalFaultTimer = new();
    private readonly ToolsHeartbeatClient _watchDogHeartbeat = new(@"D:\work\VisionPLC Fusion\Code\ToolsCommon\publish\Release\WatchDog\Runtime\heartbeat.txt");
    private readonly System.Windows.Forms.Timer _watchDogHeartbeatTimer = new();
    private readonly TabControl _tabs = new();
    private readonly Label _loginLabel = new();
    private readonly ComboBox _accountCombo = new();
    private readonly Button _loginButton = new();
    private readonly ListBox _realtimeList = new();
    private readonly ListBox _alarmList = new();
    private readonly ListBox _recipeList = new();
    private readonly ListBox _mesList = new();
    private readonly ListBox _reportList = new();
    private readonly ListBox _faultList = new();
    private readonly ListBox _plcConfigList = new();
    private readonly ListBox _plcCacheList = new();
    private readonly Button _raiseAlarmButton = new();
    private readonly Button _recoverAlarmButton = new();
    private readonly Button _exportAlarmButton = new();
    private readonly Button _saveRecipeButton = new();
    private readonly Button _mesReportButton = new();
    private readonly Button _backupButton = new();
    private readonly Button _cleanupImageButton = new();
    private readonly Button _startSimulationButton = new();
    private readonly Button _faultStartButton = new();
    private readonly Button _faultStopButton = new();
    private StandardPermissionService _permissionService;
    private UserAccount? _currentUser;
    private int _traceSequence;

    public MainForm()
    {
        _permissionService = new StandardPermissionService(_accountInitializer.CreateDefaultAccounts());
        Text = "VisionPLC Fusion Demo_Standard - 商用 WinForms 标准版";
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(1280, 820);

        BuildLayout();
        BindEvents();
        InitializeDemoData();
        StartExternalFaultMonitor();
        StartWatchDogHeartbeat();
        ApplyPermission(null);
    }

    private void BuildLayout()
    {
        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            RowCount = 2,
            Padding = new Padding(12)
        };
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 54));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.Controls.Add(BuildLoginPanel(), 0, 0);
        root.Controls.Add(BuildTabs(), 0, 1);
        Controls.Add(root);
    }

    private Control BuildLoginPanel()
    {
        var panel = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false
        };

        _accountCombo.DropDownStyle = ComboBoxStyle.DropDownList;
        _accountCombo.Width = 180;
        _accountCombo.Items.AddRange(["operator", "technician", "admin"]);
        _accountCombo.SelectedIndex = 0;

        _loginButton.Text = "登录";
        _loginButton.Width = 96;
        _loginLabel.Text = "当前未登录";
        _loginLabel.AutoSize = true;
        _loginLabel.Padding = new Padding(20, 8, 0, 0);

        panel.Controls.Add(new Label { Text = "账号：", AutoSize = true, Padding = new Padding(0, 8, 0, 0) });
        panel.Controls.Add(_accountCombo);
        panel.Controls.Add(_loginButton);
        panel.Controls.Add(_loginLabel);
        return panel;
    }

    private Control BuildTabs()
    {
        _tabs.Dock = DockStyle.Fill;
        _tabs.TabPages.Add(BuildRealtimeTab());
        _tabs.TabPages.Add(BuildPlcConfigTab());
        _tabs.TabPages.Add(BuildAlarmTab());
        _tabs.TabPages.Add(BuildRecipeTab());
        _tabs.TabPages.Add(BuildMesTab());
        _tabs.TabPages.Add(BuildReportTab());
        _tabs.TabPages.Add(BuildFaultTab());
        return _tabs;
    }

    private TabPage BuildRealtimeTab()
    {
        var page = CreateTab("实时检测");
        var button = new Button { Text = "执行一次多 PLC + 视觉检测闭环", Dock = DockStyle.Top, Height = 42 };
        _startSimulationButton.Text = "启动虚拟 PLC + 虚拟相机仿真";
        _startSimulationButton.Dock = DockStyle.Top;
        _startSimulationButton.Height = 42;
        button.Click += async (_, _) => await RunRealtimeCycleAsync();
        page.Controls.Add(ConfigureList(_realtimeList));
        page.Controls.Add(button);
        page.Controls.Add(_startSimulationButton);
        return page;
    }

    private TabPage BuildPlcConfigTab()
    {
        var page = CreateTab("PLC通信配置");
        var split = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1
        };
        split.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        split.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        split.Controls.Add(new GroupBox
        {
            Text = "协议选择 / 多站点 IP 配置（Modbus TCP + S7）",
            Dock = DockStyle.Fill,
            Controls = { ConfigureList(_plcConfigList) }
        }, 0, 0);
        split.Controls.Add(new GroupBox
        {
            Text = "断网缓存参数 / 补发日志",
            Dock = DockStyle.Fill,
            Controls = { ConfigureList(_plcCacheList) }
        }, 1, 0);
        page.Controls.Add(split);
        return page;
    }

    private TabPage BuildAlarmTab()
    {
        var page = CreateTab("报警管理");
        var panel = BuildButtonPanel(_raiseAlarmButton, _recoverAlarmButton, _exportAlarmButton);
        _raiseAlarmButton.Text = "触发分级报警";
        _recoverAlarmButton.Text = "恢复报警";
        _exportAlarmButton.Text = "全年报警导出";
        page.Controls.Add(ConfigureList(_alarmList));
        page.Controls.Add(panel);
        return page;
    }

    private TabPage BuildRecipeTab()
    {
        var page = CreateTab("产品配方");
        _saveRecipeButton.Text = "保存演示配方";
        _saveRecipeButton.Dock = DockStyle.Top;
        _saveRecipeButton.Height = 42;
        page.Controls.Add(ConfigureList(_recipeList));
        page.Controls.Add(_saveRecipeButton);
        return page;
    }

    private TabPage BuildMesTab()
    {
        var page = CreateTab("MES配置");
        _mesReportButton.Text = "执行 MES HTTP 上报演示";
        _mesReportButton.Dock = DockStyle.Top;
        _mesReportButton.Height = 42;
        page.Controls.Add(ConfigureList(_mesList));
        page.Controls.Add(_mesReportButton);
        return page;
    }

    private TabPage BuildReportTab()
    {
        var page = CreateTab("数据报表");
        var panel = BuildButtonPanel(_backupButton, _cleanupImageButton);
        _backupButton.Text = "生成双数据库备份计划";
        _cleanupImageButton.Text = "执行图片自动清理";
        page.Controls.Add(ConfigureList(_reportList));
        page.Controls.Add(panel);
        return page;
    }

    private TabPage BuildFaultTab()
    {
        var page = CreateTab("故障仿真");
        var panel = BuildButtonPanel(_faultStartButton, _faultStopButton);
        _faultStartButton.Text = "启动相机离线故障";
        _faultStopButton.Text = "停止故障";
        page.Controls.Add(ConfigureList(_faultList));
        page.Controls.Add(panel);
        return page;
    }

    private void BindEvents()
    {
        _loginButton.Click += (_, _) => Login();
        _raiseAlarmButton.Click += (_, _) => RaiseAlarm();
        _recoverAlarmButton.Click += (_, _) => RecoverAlarm();
        _exportAlarmButton.Click += (_, _) => ExportAnnualAlarms();
        _saveRecipeButton.Click += (_, _) => SaveRecipe();
        _mesReportButton.Click += async (_, _) => await ReportMesAsync();
        _backupButton.Click += (_, _) => BuildBackupPlan();
        _cleanupImageButton.Click += (_, _) => CleanupImages();
        _startSimulationButton.Click += async (_, _) => await StartVirtualSimulationAsync();
        _faultStartButton.Click += async (_, _) => await StartFaultAsync();
        _faultStopButton.Click += async (_, _) => await StopFaultAsync();
    }

    private void StartExternalFaultMonitor()
    {
        _externalFaultTimer.Interval = 1000;
        _externalFaultTimer.Tick += (_, _) => SyncExternalFaultEvents();
        _externalFaultTimer.Start();
        _faultList.Items.Insert(0, $"已启动外部故障监听：{_externalFaultBus.EventFilePath}");
    }

    private void StartWatchDogHeartbeat()
    {
        _watchDogHeartbeat.Beat();
        _watchDogHeartbeatTimer.Interval = 3000;
        _watchDogHeartbeatTimer.Tick += (_, _) => _watchDogHeartbeat.Beat();
        _watchDogHeartbeatTimer.Start();
        _plcConfigList.Items.Insert(0, "看门狗心跳已启动：每3秒写入一次心跳文件。");
    }

    private void SyncExternalFaultEvents()
    {
        foreach (var faultEvent in _externalFaultBus.ReadAll().OrderBy(x => x.OccurredAt))
        {
            if (!_handledExternalFaultIds.Add(faultEvent.EventId))
            {
                continue;
            }

            ApplyExternalFaultEvent(faultEvent);
        }
    }

    private void ApplyExternalFaultEvent(ToolsFaultEvent faultEvent)
    {
        var alarmCode = $"FAULTSIM-{faultEvent.Kind}";
        if (faultEvent.Active)
        {
            _alarmService.Raise(alarmCode, ToAlarmLevel(faultEvent.LevelText), faultEvent.DisplayName, "FaultSim故障仿真面板");
            _alarmList.Items.Insert(0, $"{alarmCode} [{faultEvent.LevelText}] {faultEvent.DisplayName} - 未恢复");
            _faultList.Items.Insert(0, $"{faultEvent.OccurredAt:HH:mm:ss} / {faultEvent.DisplayName} / 已触发 / {faultEvent.LinkageAction}");
            _plcCacheList.Items.Insert(0, $"{faultEvent.DisplayName}：已进入本地缓存保护，等待通信恢复后补发。");
            return;
        }

        _alarmService.Recover(alarmCode);
        _alarmList.Items.Insert(0, $"{alarmCode} [{faultEvent.LevelText}] {faultEvent.DisplayName} - 已恢复");
        _faultList.Items.Insert(0, $"{faultEvent.OccurredAt:HH:mm:ss} / {faultEvent.DisplayName} / 已恢复 / {faultEvent.LinkageAction}");
        _plcCacheList.Items.Insert(0, $"{faultEvent.DisplayName}：通信已恢复，缓存数据已进入补发流程。");
    }

    private static AlarmLevel ToAlarmLevel(string levelText)
    {
        if (levelText.Contains("急停", StringComparison.OrdinalIgnoreCase))
        {
            return AlarmLevel.Critical;
        }

        if (levelText.Contains("设备故障", StringComparison.OrdinalIgnoreCase))
        {
            return AlarmLevel.Error;
        }

        return AlarmLevel.Warning;
    }

    private void InitializeDemoData()
    {
        _recipeService.Save(new StandardRecipe("R-SMT-001", "SMT-A", "SMT 标准检测", "Models\\smt.onnx", 0.55f, 8.5, 9.5, true));
        _recipeService.Save(new StandardRecipe("R-BAT-001", "BAT-P", "锂电塑胶检测", "Models\\battery.onnx", 0.60f, 20, 22, true));
        RefreshRecipes();
        RefreshPareto(["划伤", "脏污", "划伤", "缺角", "划伤", "脏污"]);
        _ = InitializePlcStationsAsync();
    }

    private async Task InitializePlcStationsAsync()
    {
        await _plcService.RegisterInMemoryStationAsync(new PlcStationConfig("PLC-进料站", VisionPLC.CommonCore.Drivers.PlcDriver.PlcProtocol.ModbusTcp, "127.0.0.1", 502, 1));
        await _plcService.RegisterInMemoryStationAsync(new PlcStationConfig("PLC-下料站", VisionPLC.CommonCore.Drivers.PlcDriver.PlcProtocol.SiemensS7, "127.0.0.1", 102, 2));
        _realtimeList.Items.Add("已初始化多 PLC 站点：PLC-进料站、PLC-下料站");
    }

    private void Login()
    {
        var account = Convert.ToString(_accountCombo.SelectedItem) ?? string.Empty;
        var result = _permissionService.Login(account);
        _currentUser = result.User;
        _loginLabel.Text = result.Success && result.User is not null
            ? $"当前用户：{result.User.DisplayName} / {result.User.Role}"
            : result.Message;
        ApplyPermission(_currentUser);
    }

    private void ApplyPermission(UserAccount? user)
    {
        var canOperate = user is not null;
        var canTechnician = user is not null && _permissionService.HasPermission(user, StandardRole.Technician);
        var canAdmin = user is not null && _permissionService.HasPermission(user, StandardRole.Administrator);

        _raiseAlarmButton.Enabled = canOperate;
        _recoverAlarmButton.Enabled = canTechnician;
        _saveRecipeButton.Enabled = canTechnician;
        _mesReportButton.Enabled = canTechnician;
        _backupButton.Enabled = canAdmin;
        _cleanupImageButton.Enabled = canAdmin;
        _exportAlarmButton.Enabled = canAdmin;
        _startSimulationButton.Enabled = canOperate;
        _faultStartButton.Enabled = canTechnician;
        _faultStopButton.Enabled = canTechnician;
    }

    private async Task RunRealtimeCycleAsync()
    {
        RequireLogin();
        RefreshPlcConfiguration();
        var traceId = $"STD{DateTime.Now:yyyyMMddHHmmss}{Interlocked.Increment(ref _traceSequence):000}";
        var ocr = new OcrMeasurementService().Measure(new VisionPLC.CommonCore.Drivers.VisionCaptureDriver.ImageFrame(traceId, [1, 2, 3], 640, 480, DateTimeOffset.Now, "SMT-OK-2026"));
        _realtimeList.Items.Insert(0, $"{traceId} 检测完成，OCR={ocr.Text}，尺寸={ocr.WidthMillimeter}x{ocr.HeightMillimeter}mm，站点数={_plcService.StationNames.Count}");
        if (_currentUser is not null)
        {
            await new StandardAuditService(_auditWriter).WriteAsync(_currentUser, "INSPECT", $"执行检测 {traceId}");
        }
    }

    private async Task StartVirtualSimulationAsync()
    {
        RequireLogin();
        var result = await _simulationService.RunOneCycleAsync("STD");
        _realtimeList.Items.Insert(0, $"{result.TraceId} 虚拟仿真完成，PLC={result.PlcStationName}，Camera={result.CameraSource}，Result={(result.IsOk ? "OK" : "NG")}，OCR={result.OcrText}，Cycle={result.CycleTimeMilliseconds}ms");
        if (_currentUser is not null)
        {
            await new StandardAuditService(_auditWriter).WriteAsync(_currentUser, "SIMULATION", $"启动标准版虚拟仿真 {result.TraceId}");
        }
    }

    private void RefreshPlcConfiguration()
    {
        _plcConfigList.Items.Clear();
        foreach (var row in _plcService.BuildStationRows())
        {
            _plcConfigList.Items.Add(row);
        }

        _plcCacheList.Items.Clear();
        foreach (var row in _plcService.BuildCacheRows())
        {
            _plcCacheList.Items.Add(row);
        }
    }

    private void RaiseAlarm()
    {
        RequireLogin();
        _alarmService.Raise("ALM-CAM-001", AlarmLevel.Warning, "相机帧率低于阈值", "Camera-1");
        RefreshAlarms();
    }

    private void RecoverAlarm()
    {
        RequireLogin(StandardRole.Technician);
        _alarmService.Recover("ALM-CAM-001");
        RefreshAlarms();
    }

    private void ExportAnnualAlarms()
    {
        RequireLogin(StandardRole.Administrator);
        var rows = _alarmService.BuildAnnualExportRows(DateTime.Now.Year);
        var filePath = Path.Combine(AppSettings.BackupDirectory, $"全年报警_{DateTime.Now:yyyyMMddHHmmss}.xlsx");
        new ExcelExportTool().ExportRows(filePath, "Alarms", rows);
        _alarmList.Items.Insert(0, $"全年报警已导出：{filePath}");
    }

    private void SaveRecipe()
    {
        RequireLogin(StandardRole.Technician);
        var recipe = new StandardRecipe("R-DEMO-STD", "DEMO-PROD", "标准版演示产品", "Models\\demo_standard.onnx", 0.58f, 10, 11, true);
        _recipeService.Save(recipe);
        RefreshRecipes();
    }

    private async Task ReportMesAsync()
    {
        RequireLogin(StandardRole.Technician);
        using var httpClient = new HttpClient(new DemoMesHandler()) { BaseAddress = new Uri("http://127.0.0.1") };
        var service = new MesHttpReportService(httpClient, new MesConfiguration("/api/mes/inspection", true, "LINE-STD-01"));
        var result = await service.ReportAsync(new MesInspectionPayload("TRACE-MES-001", "SMT-A", true, 0, DateTimeOffset.Now));
        _mesList.Items.Insert(0, result.Message);
    }

    private void BuildBackupPlan()
    {
        RequireLogin(StandardRole.Administrator);
        var service = new DualDatabaseBackupService();
        var plans = service.BuildPlans(new DualDatabaseBackupOptions(
            new MySqlBackupOptions("mysqldump", "127.0.0.1", 3306, "root", "12345678", "visionplc_standard", AppSettings.BackupDirectory),
            new MySqlBackupOptions("mysqldump", "127.0.0.1", 3306, "root", "12345678", "visionplc_standard_archive", AppSettings.BackupDirectory)));

        _reportList.Items.Clear();
        foreach (var plan in plans)
        {
            _reportList.Items.Add($"{plan.DatabaseName} -> {plan.OutputFile}");
        }
    }

    private void CleanupImages()
    {
        RequireLogin(StandardRole.Administrator);
        var directory = Path.Combine(AppContext.BaseDirectory, "CapturedImages");
        Directory.CreateDirectory(directory);
        var result = new ImageCleanupService().Cleanup(directory, TimeSpan.FromDays(30));
        _reportList.Items.Insert(0, $"图片自动清理完成，删除 {result.DeletedCount} 个过期文件");
    }

    private async Task StartFaultAsync()
    {
        RequireLogin(StandardRole.Technician);
        await _faultService.StartAsync(new FaultScenario("FAULT-CAMERA-OFFLINE", "相机离线故障", TimeSpan.FromMinutes(5)));
        RefreshFaults();
    }

    private async Task StopFaultAsync()
    {
        RequireLogin(StandardRole.Technician);
        await _faultService.StopAsync("FAULT-CAMERA-OFFLINE");
        RefreshFaults();
    }

    private void RefreshAlarms()
    {
        _alarmList.Items.Clear();
        foreach (var alarm in _alarmService.Alarms.OrderByDescending(x => x.OccurredAt))
        {
            _alarmList.Items.Add($"{alarm.Code} [{alarm.Level}] {alarm.Message} - {(alarm.IsRecovered ? "已恢复" : "未恢复")}");
        }
    }

    private void RefreshRecipes()
    {
        _recipeList.Items.Clear();
        foreach (var recipe in _recipeService.Recipes)
        {
            _recipeList.Items.Add($"{recipe.RecipeId} / {recipe.ProductName} / 阈值 {recipe.ConfidenceThreshold}");
        }
    }

    private void RefreshPareto(IEnumerable<string> defects)
    {
        _reportList.Items.Clear();
        foreach (var item in _paretoService.Build(defects))
        {
            _reportList.Items.Add($"{item.DefectName}：{item.Count} 次，占比 {item.Ratio:P2}");
        }
    }

    private void RefreshFaults()
    {
        _faultList.Items.Clear();
        foreach (var state in _faultService.States)
        {
            _faultList.Items.Add($"{state.Code} / {state.Description} / {(state.IsActive ? "生效" : "停止")}");
        }
    }

    private void RequireLogin(StandardRole requiredRole = StandardRole.Operator)
    {
        if (_currentUser is null)
        {
            throw new InvalidOperationException("请先登录账号。");
        }

        if (!_permissionService.HasPermission(_currentUser, requiredRole))
        {
            throw new UnauthorizedAccessException($"当前账号无 {requiredRole} 权限。");
        }
    }

    private static TabPage CreateTab(string title)
    {
        return new TabPage(title) { Padding = new Padding(8) };
    }

    private static FlowLayoutPanel BuildButtonPanel(params Button[] buttons)
    {
        var panel = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 48,
            FlowDirection = FlowDirection.LeftToRight
        };

        foreach (var button in buttons)
        {
            button.Width = 150;
            button.Height = 34;
            panel.Controls.Add(button);
        }

        return panel;
    }

    private static ListBox ConfigureList(ListBox list)
    {
        list.Dock = DockStyle.Fill;
        list.HorizontalScrollbar = true;
        return list;
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        _externalFaultTimer.Stop();
        _externalFaultTimer.Dispose();
        _watchDogHeartbeatTimer.Stop();
        _watchDogHeartbeatTimer.Dispose();
        base.OnFormClosed(e);
    }

    private sealed class DemoMesHandler : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK));
        }
    }
}

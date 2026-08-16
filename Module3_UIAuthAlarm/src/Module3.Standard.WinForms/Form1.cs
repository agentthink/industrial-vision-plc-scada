using System.ComponentModel;
using System.Media;
using Common.Alarm;
using Common.Auth;
using Common.Log;

namespace Module3.Standard.WinForms;

public partial class Form1 : Form
{
    private readonly IPasswordHasher _passwordHasher = new BCryptPasswordHasher();
    private readonly InMemoryAuditLogRepository _auditRepository = new();
    private readonly InMemoryAlarmRepository _alarmRepository = new();
    private readonly InMemoryAlarmNotifier _alarmNotifier = new();
    private readonly BindingList<DetectionRecord> _records = [];
    private readonly BindingList<AlarmRecord> _alarmItems = [];
    private readonly BindingList<string> _globalAlarmMessages = [];
    private readonly Dictionary<Module3Permission, Control[]> _permissionControls = [];

    private AuthService _authService = null!;
    private PermissionService _permissionService = null!;
    private AuditService _auditService = null!;
    private AlarmService _alarmService = null!;
    private FaultSimulationService _faultSimulation = null!;

    private Module3User? _currentUser;
    private Label _currentUserLabel = null!;
    private Label _statusGreen = null!;
    private Label _statusYellow = null!;
    private Label _statusRed = null!;
    private Label _totalLabel = null!;
    private Label _okLabel = null!;
    private Label _ngLabel = null!;
    private Label _yieldLabel = null!;
    private TabControl _stationTabs = null!;
    private DataGridView _recordGrid = null!;
    private DataGridView _alarmGrid = null!;
    private ListBox _globalAlarmList = null!;
    private Button _editVisionButton = null!;
    private Button _editCameraButton = null!;
    private Button _resetFaultButton = null!;
    private Button _plcConfigButton = null!;
    private Button _mesConfigButton = null!;
    private Button _accountButton = null!;
    private Button _backupButton = null!;

    public Form1()
    {
        InitializeComponent();
        InitializeServices();
        BuildLayout();
        BindData();
        LoginRequired();
        RefreshCounters();
        ApplyPermissions();
    }

    private void InitializeServices()
    {
        var users = SeedUsers.Create(_passwordHasher);
        _authService = new AuthService(new InMemoryUserRepository(users), _passwordHasher);
        _auditService = new AuditService(_auditRepository);
        _permissionService = new PermissionService(_auditService);
        _alarmService = new AlarmService(_alarmRepository, _alarmNotifier, _auditService);
        _faultSimulation = new FaultSimulationService(_alarmService);
    }

    private void BuildLayout()
    {
        Text = "Module3_UIAuthAlarm - Demo_Standard 权限报警标准版";
        WindowState = FormWindowState.Maximized;
        MinimumSize = new Size(1280, 760);
        BackColor = Color.FromArgb(18, 28, 38);

        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 4,
            Padding = new Padding(10)
        };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 62));
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 38));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 58));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 52));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 38));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 72));
        Controls.Add(root);

        _stationTabs = new TabControl { Dock = DockStyle.Fill, Font = new Font("Microsoft YaHei UI", 11, FontStyle.Bold) };
        foreach (var station in new[] { "工位-01 上料检测", "工位-02 尺寸复检", "工位-03 出料复判" })
        {
            _stationTabs.TabPages.Add(station, station);
        }
        _stationTabs.SelectedIndexChanged += (_, _) => AddRecord($"切换到 {_stationTabs.SelectedTab?.Text}", true);
        root.Controls.Add(_stationTabs, 0, 0);

        var topRight = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft };
        _currentUserLabel = BuildInfoLabel("未登录");
        topRight.Controls.Add(BuildButton("重新登录", (_, _) => LoginRequired()));
        topRight.Controls.Add(_currentUserLabel);
        root.Controls.Add(topRight, 1, 0);

        var cameraPanel = new Panel { Dock = DockStyle.Fill, BackColor = Color.FromArgb(8, 18, 28), Padding = new Padding(12) };
        var cameraTitle = BuildSectionLabel("实时相机画面区域");
        var cameraView = new Label
        {
            Dock = DockStyle.Fill,
            Text = "CAMERA LIVE\n640 x 480\nStandard multi-station preview",
            ForeColor = Color.FromArgb(50, 220, 180),
            BackColor = Color.FromArgb(2, 10, 18),
            BorderStyle = BorderStyle.FixedSingle,
            TextAlign = ContentAlignment.MiddleCenter,
            Font = new Font("Consolas", 24, FontStyle.Bold)
        };
        cameraPanel.Controls.Add(cameraView);
        cameraPanel.Controls.Add(cameraTitle);
        cameraTitle.Dock = DockStyle.Top;
        root.Controls.Add(cameraPanel, 0, 1);

        var rightPanel = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 3, ColumnCount = 1 };
        rightPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 90));
        rightPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 170));
        rightPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.Controls.Add(rightPanel, 1, 1);

        var statusPanel = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.LeftToRight };
        _statusGreen = BuildLamp("绿运行", Color.LimeGreen);
        _statusYellow = BuildLamp("黄预警", Color.Goldenrod);
        _statusRed = BuildLamp("红故障", Color.DarkRed);
        statusPanel.Controls.AddRange([_statusGreen, _statusYellow, _statusRed]);
        rightPanel.Controls.Add(statusPanel, 0, 0);

        var counterPanel = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 2 };
        counterPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        counterPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        counterPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
        counterPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
        _totalLabel = BuildMetric("总产量", "0");
        _okLabel = BuildMetric("OK数量", "0");
        _ngLabel = BuildMetric("NG数量", "0");
        _yieldLabel = BuildMetric("实时良率", "0.00%");
        counterPanel.Controls.Add(_totalLabel, 0, 0);
        counterPanel.Controls.Add(_okLabel, 1, 0);
        counterPanel.Controls.Add(_ngLabel, 0, 1);
        counterPanel.Controls.Add(_yieldLabel, 1, 1);
        rightPanel.Controls.Add(counterPanel, 0, 1);

        var actionPanel = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoScroll = true };
        _editVisionButton = BuildButton("修改视觉工艺参数", (_, _) => ModifyParameter(Module3Permission.EditVisionRecipe, "VisionThreshold", "0.55", "0.62"));
        _editCameraButton = BuildButton("调整相机参数", (_, _) => ModifyParameter(Module3Permission.EditCameraParameter, "Exposure", "8000", "9000"));
        _resetFaultButton = BuildButton("故障复位", async (_, _) => await ResetFirstAlarmAsync());
        _plcConfigButton = BuildButton("PLC通信配置", (_, _) => Guard(Module3Permission.EditPlcConfig, "PLC配置页面已打开。"));
        _mesConfigButton = BuildButton("MES设置", (_, _) => Guard(Module3Permission.EditMesConfig, "MES配置页面已打开。"));
        _accountButton = BuildButton("账号管理", (_, _) => Guard(Module3Permission.ManageAccount, "账号管理页面已打开。"));
        _backupButton = BuildButton("数据库备份", (_, _) => Guard(Module3Permission.BackupDatabase, "数据库备份任务已创建。"));
        actionPanel.Controls.AddRange([
            _editVisionButton, _editCameraButton, _resetFaultButton,
            _plcConfigButton, _mesConfigButton, _accountButton, _backupButton,
            BuildButton("仿真PLC断线", async (_, _) => await TriggerFaultAsync(FaultSimulationScene.PlcDisconnected)),
            BuildButton("仿真相机离线", async (_, _) => await TriggerFaultAsync(FaultSimulationScene.CameraOffline)),
            BuildButton("仿真磁盘不足", async (_, _) => await TriggerFaultAsync(FaultSimulationScene.DiskSpaceLow)),
            BuildButton("仿真设备急停", async (_, _) => await TriggerFaultAsync(FaultSimulationScene.EmergencyStop))
        ]);
        rightPanel.Controls.Add(actionPanel, 0, 2);

        _recordGrid = BuildGrid();
        root.Controls.Add(_recordGrid, 0, 2);
        _alarmGrid = BuildGrid();
        root.Controls.Add(_alarmGrid, 1, 2);

        _globalAlarmList = new ListBox
        {
            Dock = DockStyle.Fill,
            BackColor = Color.FromArgb(80, 0, 0),
            ForeColor = Color.White,
            Font = new Font("Microsoft YaHei UI", 12, FontStyle.Bold)
        };
        root.Controls.Add(_globalAlarmList, 0, 3);
        root.SetColumnSpan(_globalAlarmList, 2);

        _permissionControls[Module3Permission.EditVisionRecipe] = [_editVisionButton];
        _permissionControls[Module3Permission.EditCameraParameter] = [_editCameraButton];
        _permissionControls[Module3Permission.ResetFault] = [_resetFaultButton];
        _permissionControls[Module3Permission.EditPlcConfig] = [_plcConfigButton];
        _permissionControls[Module3Permission.EditMesConfig] = [_mesConfigButton];
        _permissionControls[Module3Permission.ManageAccount] = [_accountButton];
        _permissionControls[Module3Permission.BackupDatabase] = [_backupButton];
    }

    private void BindData()
    {
        _recordGrid.DataSource = _records;
        _alarmGrid.DataSource = _alarmItems;
        _globalAlarmList.DataSource = _globalAlarmMessages;
    }

    private async void LoginRequired()
    {
        using var login = new LoginDialog(_authService);
        if (login.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        _currentUser = login.CurrentUser;
        _currentUserLabel.Text = $"当前用户：{_currentUser!.DisplayName} / {_currentUser.Role}";
        AddRecord($"{_currentUser.DisplayName} 登录系统", true);
        await _auditService.RecordParameterChangeAsync(_currentUser.Account, _currentUser.DisplayName, "LOGIN", "GLOBAL", "Session", "None", "Online");
        ApplyPermissions();
    }

    private void ApplyPermissions()
    {
        foreach (var item in _permissionControls)
        {
            var allowed = _permissionService.HasPermission(_currentUser, item.Key);
            foreach (var control in item.Value)
            {
                control.Enabled = allowed;
            }
        }
    }

    private async void ModifyParameter(Module3Permission permission, string name, string oldValue, string newValue)
    {
        if (!await TryEnsurePermissionAsync(permission))
        {
            return;
        }

        await _auditService.RecordParameterChangeAsync(_currentUser!.Account, _currentUser.DisplayName, "PARAM_CHANGE", CurrentStationCode(), name, oldValue, newValue);
        AddRecord($"{name}: {oldValue} -> {newValue}", true);
    }

    private async void Guard(Module3Permission permission, string successMessage)
    {
        if (!await TryEnsurePermissionAsync(permission))
        {
            return;
        }

        AddRecord(successMessage, true);
    }

    private async Task<bool> TryEnsurePermissionAsync(Module3Permission permission)
    {
        try
        {
            await _permissionService.EnsurePermissionAsync(_currentUser, permission, CurrentStationCode());
            return true;
        }
        catch (UnauthorizedAccessException ex)
        {
            MessageBox.Show(this, ex.Message, "越权拦截", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            AddRecord(ex.Message, false);
            return false;
        }
    }

    private async Task TriggerFaultAsync(FaultSimulationScene scene)
    {
        if (_currentUser is null)
        {
            return;
        }

        var alarm = await _faultSimulation.TriggerAsync(scene, CurrentStationCode(), _currentUser.Account);
        _alarmItems.Insert(0, alarm);
        _globalAlarmMessages.Insert(0, $"{alarm.TriggeredAt:HH:mm:ss} [{alarm.Severity}] {alarm.StationCode} {alarm.Message}");
        _statusRed.BackColor = Color.Red;
        SystemSounds.Exclamation.Play();
        MessageBox.Show(this, alarm.Message, "全局报警", MessageBoxButtons.OK, MessageBoxIcon.Error);
    }

    private async Task ResetFirstAlarmAsync()
    {
        if (!await TryEnsurePermissionAsync(Module3Permission.ResetFault) || _alarmItems.Count == 0)
        {
            return;
        }

        var alarm = _alarmItems[0];
        if (await _alarmService.ResetAsync(alarm.AlarmCode, _currentUser!.Account))
        {
            _globalAlarmMessages.Insert(0, $"{DateTime.Now:HH:mm:ss} 报警已复位：{alarm.AlarmCode}");
            _statusRed.BackColor = Color.DarkRed;
            AddRecord($"报警复位：{alarm.AlarmCode}", true);
        }
    }

    private void AddRecord(string message, bool ok)
    {
        _records.Insert(0, new DetectionRecord(DateTime.Now, CurrentStationCode(), message, ok ? "OK" : "NG"));
        RefreshCounters();
    }

    private void RefreshCounters()
    {
        var total = _records.Count;
        var ok = _records.Count(x => x.Result == "OK");
        var ng = total - ok;
        _totalLabel.Text = $"总产量\n{total}";
        _okLabel.Text = $"OK数量\n{ok}";
        _ngLabel.Text = $"NG数量\n{ng}";
        _yieldLabel.Text = $"实时良率\n{(total == 0 ? 0 : ok * 100.0 / total):F2}%";
    }

    private string CurrentStationCode() => $"ST{_stationTabs.SelectedIndex + 1:00}";

    private static Label BuildSectionLabel(string text)
        => new() { Text = text, ForeColor = Color.White, Height = 32, TextAlign = ContentAlignment.MiddleLeft, Font = new Font("Microsoft YaHei UI", 12, FontStyle.Bold) };

    private static Label BuildInfoLabel(string text)
        => new() { Text = text, ForeColor = Color.White, AutoSize = true, Padding = new Padding(12), Font = new Font("Microsoft YaHei UI", 10, FontStyle.Bold) };

    private static Label BuildLamp(string text, Color color)
        => new() { Text = text, BackColor = color, ForeColor = Color.White, AutoSize = false, Width = 120, Height = 48, Margin = new Padding(8), TextAlign = ContentAlignment.MiddleCenter, Font = new Font("Microsoft YaHei UI", 10, FontStyle.Bold) };

    private static Label BuildMetric(string title, string value)
        => new() { Text = $"{title}\n{value}", Dock = DockStyle.Fill, BackColor = Color.FromArgb(22, 48, 68), ForeColor = Color.White, TextAlign = ContentAlignment.MiddleCenter, Font = new Font("Consolas", 14, FontStyle.Bold), Margin = new Padding(4) };

    private static Button BuildButton(string text, EventHandler onClick)
    {
        var button = new Button { Text = text, Width = 150, Height = 42, Margin = new Padding(6), BackColor = Color.FromArgb(34, 76, 108), ForeColor = Color.White, FlatStyle = FlatStyle.Flat };
        button.Click += onClick;
        return button;
    }

    private static DataGridView BuildGrid()
        => new()
        {
            Dock = DockStyle.Fill,
            AutoGenerateColumns = true,
            ReadOnly = true,
            AllowUserToAddRows = false,
            BackgroundColor = Color.FromArgb(10, 18, 26),
            ForeColor = Color.Black
        };

    private sealed record DetectionRecord(DateTime Time, string Station, string Message, string Result);
}

public sealed class LoginDialog : Form
{
    private readonly AuthService _authService;
    private readonly TextBox _account = new() { Text = SeedUsers.OperatorAccount };
    private readonly TextBox _password = new() { Text = "Operator@123", UseSystemPasswordChar = true };

    public Module3User? CurrentUser { get; private set; }

    public LoginDialog(AuthService authService)
    {
        _authService = authService;
        Text = "开机强制登录";
        Width = 360;
        Height = 220;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        StartPosition = FormStartPosition.CenterParent;
        MaximizeBox = false;
        MinimizeBox = false;

        var panel = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(16), RowCount = 3, ColumnCount = 2 };
        panel.Controls.Add(new Label { Text = "账号", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft }, 0, 0);
        panel.Controls.Add(_account, 1, 0);
        panel.Controls.Add(new Label { Text = "密码", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft }, 0, 1);
        panel.Controls.Add(_password, 1, 1);
        var loginButton = new Button { Text = "登录", Dock = DockStyle.Right };
        loginButton.Click += async (_, _) => await LoginAsync();
        panel.Controls.Add(loginButton, 1, 2);
        Controls.Add(panel);
    }

    private async Task LoginAsync()
    {
        var result = await _authService.LoginAsync(_account.Text.Trim(), _password.Text);
        if (!result.Success)
        {
            MessageBox.Show(this, result.Message, "登录失败", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        CurrentUser = result.User;
        DialogResult = DialogResult.OK;
        Close();
    }
}

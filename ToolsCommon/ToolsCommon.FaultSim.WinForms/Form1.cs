namespace ToolsCommon.FaultSim.WinForms;

using System.ComponentModel;
using System.Media;
using ToolsCommon.Core.DiskMonitor;
using ToolsCommon.Core.FaultSim;
using ToolsCommon.Core.LogManage;

public partial class Form1 : Form
{
    private readonly InMemoryAlarmPopup _alarmPopup = new();
    private readonly InMemoryInterlockController _interlock = new();
    private readonly BindingList<FaultRow> _rows = [];
    private readonly BindingList<string> _logs = [];
    private readonly FaultSimulationService _faultService;
    private readonly DiskMonitorService _diskMonitor;

    public Form1()
    {
        InitializeComponent();
        GlobalLog.Configure(new LogManageOptions(Path.Combine(AppContext.BaseDirectory, "Log"), 30), new LogContext("演示操作员", "故障仿真面板"));
        _faultService = new FaultSimulationService(_alarmPopup, _interlock);

        var diskProvider = new ConfigurableDiskSpaceProvider(100L * 1024 * 1024 * 1024, 5L * 1024 * 1024 * 1024);
        _diskMonitor = new DiskMonitorService(new DiskMonitorOptions("D:\\", 10L * 1024 * 1024 * 1024, TimeSpan.FromSeconds(5)), diskProvider);
        _diskMonitor.WarningRaised += (_, snapshot) => AddLog($"磁盘容量预警：剩余空间 {snapshot.FreeBytes} 字节");

        BuildLayout();
    }

    private void BuildLayout()
    {
        Text = "通用工具-故障仿真面板";
        Width = 1180;
        Height = 740;
        BackColor = Color.FromArgb(18, 28, 38);

        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 3,
            Padding = new Padding(12)
        };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 48));
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 52));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 56));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 58));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 42));
        Controls.Add(root);

        var title = new Label
        {
            Text = "可编程控制器 / 相机 / 磁盘 / AI模型 / 急停 故障仿真面板",
            ForeColor = Color.White,
            Font = new Font("Microsoft YaHei UI", 14, FontStyle.Bold),
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft
        };
        root.Controls.Add(title, 0, 0);
        root.SetColumnSpan(title, 2);

        var buttonPanel = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoScroll = true };
        foreach (var scenario in _faultService.Scenarios)
        {
            buttonPanel.Controls.Add(BuildButton($"触发{scenario.DisplayName}", (_, _) => Trigger(scenario.Kind)));
            buttonPanel.Controls.Add(BuildButton($"恢复{scenario.DisplayName}", (_, _) => Recover(scenario.Kind)));
        }
        buttonPanel.Controls.Add(BuildButton("检查磁盘阈值", (_, _) => _diskMonitor.CheckOnce()));
        root.Controls.Add(buttonPanel, 0, 1);

        var grid = new DataGridView
        {
            Dock = DockStyle.Fill,
            AutoGenerateColumns = false,
            ReadOnly = true,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            DataSource = _rows
        };
        grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "故障场景", DataPropertyName = nameof(FaultRow.Scenario), Width = 160 });
        grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "报警等级", DataPropertyName = nameof(FaultRow.Level), Width = 120 });
        grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "当前状态", DataPropertyName = nameof(FaultRow.State), Width = 100 });
        grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "联动动作", DataPropertyName = nameof(FaultRow.LinkageAction), AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill });
        grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "发生时间", DataPropertyName = nameof(FaultRow.Time), Width = 180 });
        root.Controls.Add(grid, 1, 1);

        var logList = new ListBox
        {
            Dock = DockStyle.Fill,
            DataSource = _logs,
            BackColor = Color.FromArgb(6, 14, 22),
            ForeColor = Color.White
        };
        root.Controls.Add(logList, 0, 2);
        root.SetColumnSpan(logList, 2);
    }

    private void Trigger(FaultScenarioKind kind)
    {
        var fault = _faultService.Trigger(kind);
        _rows.Insert(0, new FaultRow(
            fault.Scenario.DisplayName,
            ToLevelText(fault.Scenario.Level),
            "已触发",
            fault.Scenario.LinkageAction,
            fault.OccurredAt.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss")));

        AddLog($"已触发{fault.Scenario.DisplayName}；系统已执行联锁保护，必要时缓存本地业务数据。");
        SystemSounds.Exclamation.Play();
        MessageBox.Show(this, $"{fault.Scenario.DisplayName}已触发。\r\n联动动作：{fault.Scenario.LinkageAction}", "故障已触发", MessageBoxButtons.OK, MessageBoxIcon.Warning);
    }

    private void Recover(FaultScenarioKind kind)
    {
        var fault = _faultService.Recover(kind);
        _rows.Insert(0, new FaultRow(
            fault.Scenario.DisplayName,
            ToLevelText(fault.Scenario.Level),
            "已恢复",
            fault.Scenario.LinkageAction,
            fault.OccurredAt.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss")));

        AddLog($"{fault.Scenario.DisplayName}已恢复；通信恢复后可继续补发缓存数据。");
    }

    private void AddLog(string message) => _logs.Insert(0, $"{DateTime.Now:HH:mm:ss} {message}");

    private static string ToLevelText(FaultLevel level) => level switch
    {
        FaultLevel.Warning => "一级预警",
        FaultLevel.DeviceFault => "二级设备故障",
        FaultLevel.EmergencyStop => "三级急停",
        _ => "未知等级"
    };

    private static Button BuildButton(string text, EventHandler handler)
    {
        var button = new Button
        {
            Text = text,
            Width = 210,
            Height = 40,
            Margin = new Padding(6),
            BackColor = Color.FromArgb(34, 76, 108),
            ForeColor = Color.White
        };
        button.Click += handler;
        return button;
    }

    private sealed record FaultRow(string Scenario, string Level, string State, string LinkageAction, string Time);
}

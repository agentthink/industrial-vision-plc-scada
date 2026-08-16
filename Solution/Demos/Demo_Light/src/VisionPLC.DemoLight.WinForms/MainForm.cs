using VisionPLC.CommonCore.DataStorage;
using VisionPLC.CommonCore.Drivers.PlcDriver;
using VisionPLC.CommonCore.Drivers.VisionCaptureDriver;
using VisionPLC.CommonCore.VisionEngine;
using VisionPLC.DemoLight.WinForms.Models;
using VisionPLC.DemoLight.WinForms.Services;

namespace VisionPLC.DemoLight.WinForms;

/// <summary>
/// Demo_Light 主窗体，只保留虚拟产线最小闭环。
/// </summary>
internal sealed class MainForm : Form
{
    private readonly PictureBox _cameraPicture = new();
    private readonly Label _statusLabel = new();
    private readonly Label _totalLabel = new();
    private readonly Label _okLabel = new();
    private readonly Label _ngLabel = new();
    private readonly Label _yieldLabel = new();
    private readonly Button _initializeButton = new();
    private readonly Button _runOnceButton = new();
    private readonly Button _autoRunButton = new();
    private readonly Button _stopButton = new();
    private readonly DataGridView _recordGrid = new();
    private readonly BindingSource _recordBindingSource = new();
    private readonly System.Windows.Forms.Timer _autoTimer = new();
    private readonly List<InspectionRecord> _records = [];

    private VirtualProductionLine? _productionLine;
    private bool _isBusy;
    private int _okCount;
    private int _ngCount;

    public MainForm()
    {
        Text = "VisionPLC Fusion Demo_Light - 轻量化虚拟产线";
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(1180, 760);

        BuildLayout();
        BindEvents();
        UpdateStatistics();
    }

    private void BuildLayout()
    {
        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 2,
            Padding = new Padding(12)
        };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 58));
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 42));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 62));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 38));

        var recordPanel = BuildRecordPanel();
        root.Controls.Add(BuildCameraPanel(), 0, 0);
        root.Controls.Add(BuildReportPanel(), 1, 0);
        root.Controls.Add(recordPanel, 0, 1);
        root.SetColumnSpan(recordPanel, 2);

        Controls.Add(root);
    }

    private Control BuildCameraPanel()
    {
        var group = new GroupBox
        {
            Text = "相机画面",
            Dock = DockStyle.Fill
        };

        _cameraPicture.Dock = DockStyle.Fill;
        _cameraPicture.BackColor = Color.FromArgb(24, 28, 36);
        _cameraPicture.SizeMode = PictureBoxSizeMode.CenterImage;
        group.Controls.Add(_cameraPicture);
        return group;
    }

    private Control BuildReportPanel()
    {
        var group = new GroupBox
        {
            Text = "产量统计 / 仿真操作面板",
            Dock = DockStyle.Fill
        };

        var panel = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 8,
            Padding = new Padding(12)
        };
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 45));
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 55));
        for (var i = 0; i < 8; i++)
        {
            panel.RowStyles.Add(new RowStyle(SizeType.Absolute, i < 5 ? 42 : 52));
        }

        _statusLabel.Text = "状态：待初始化";
        _statusLabel.AutoSize = true;
        panel.Controls.Add(_statusLabel, 0, 0);
        panel.SetColumnSpan(_statusLabel, 2);

        AddMetric(panel, 1, "总产量", _totalLabel);
        AddMetric(panel, 2, "OK 数", _okLabel);
        AddMetric(panel, 3, "NG 数", _ngLabel);
        AddMetric(panel, 4, "良率", _yieldLabel);

        ConfigureButton(_initializeButton, "初始化数据库/产线");
        ConfigureButton(_runOnceButton, "单次触发检测");
        ConfigureButton(_autoRunButton, "一键启动虚拟产线");
        ConfigureButton(_stopButton, "停止仿真");

        panel.Controls.Add(_initializeButton, 0, 5);
        panel.Controls.Add(_runOnceButton, 1, 5);
        panel.Controls.Add(_autoRunButton, 0, 6);
        panel.Controls.Add(_stopButton, 1, 6);

        var operatorLabel = new Label
        {
            Text = "当前操作工：苏晓岚（suxiaolan）",
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            ForeColor = Color.FromArgb(35, 90, 160)
        };
        panel.Controls.Add(operatorLabel, 0, 7);
        panel.SetColumnSpan(operatorLabel, 2);

        group.Controls.Add(panel);
        return group;
    }

    private Control BuildRecordPanel()
    {
        var group = new GroupBox
        {
            Text = "检测记录列表",
            Dock = DockStyle.Fill
        };

        _recordGrid.Dock = DockStyle.Fill;
        _recordGrid.AutoGenerateColumns = true;
        _recordGrid.ReadOnly = true;
        _recordGrid.AllowUserToAddRows = false;
        _recordGrid.AllowUserToDeleteRows = false;
        _recordGrid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        _recordGrid.DataSource = _recordBindingSource;
        group.Controls.Add(_recordGrid);
        return group;
    }

    private void BindEvents()
    {
        _initializeButton.Click += async (_, _) => await InitializeDemoAsync();
        _runOnceButton.Click += async (_, _) => await RunOneCycleAsync();
        _autoRunButton.Click += (_, _) => StartAutoRun();
        _stopButton.Click += (_, _) => StopAutoRun();
        _autoTimer.Interval = 1200;
        _autoTimer.Tick += async (_, _) => await RunOneCycleAsync();
        FormClosing += async (_, _) => await DisposeProductionLineAsync();
    }

    private async Task InitializeDemoAsync()
    {
        try
        {
            SetBusy(true, "状态：正在初始化 MySQL 与虚拟产线...");
            await DisposeProductionLineAsync();

            var databaseExecutor = new MySqlDatabaseExecutor(AppSettings.DatabaseConnectionString);
            var initializer = new DatabaseInitializer(AppSettings.ServerConnectionString, databaseExecutor);
            await initializer.InitializeAsync();

            var repository = new InspectionRecordRepository(databaseExecutor);
            var plcDriver = LightPlcDriverFactory.CreateSingleVirtualModbusDriver();
            var modbusSlave = new VirtualModbusSlaveAdapter(plcDriver);
            var camera = new VirtualCameraDriver(CreateVirtualFrames());
            var visionEngine = new SimulatedYoloInferenceEngine();

            _productionLine = new VirtualProductionLine(plcDriver, modbusSlave, camera, visionEngine, repository);
            await _productionLine.StartAsync();
            _records.Clear();
            _okCount = 0;
            _ngCount = 0;
            UpdateStatistics();
            RefreshRecordGrid();
            SetCameraImage("等待来料", Color.SteelBlue, true);
            SetBusy(false, "状态：初始化完成，可启动虚拟产线");
        }
        catch (Exception ex)
        {
            SetBusy(false, "状态：初始化失败");
            MessageBox.Show(this, ex.Message, "初始化失败", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private async Task RunOneCycleAsync()
    {
        if (_isBusy)
        {
            return;
        }

        if (_productionLine is null)
        {
            await InitializeDemoAsync();
            if (_productionLine is null)
            {
                return;
            }
        }

        try
        {
            SetBusy(true, "状态：正在执行虚拟来料检测...");
            var result = await _productionLine.RunOneCycleAsync();
            _records.Insert(0, result.Record);
            if (result.Record.IsOk)
            {
                _okCount++;
            }
            else
            {
                _ngCount++;
            }

            SetCameraImage($"{result.Frame.Source}\r\n{result.Inference.Message}", result.Record.IsOk ? Color.SeaGreen : Color.Firebrick, result.Record.IsOk);
            RefreshRecordGrid();
            UpdateStatistics();
            SetBusy(false, result.Record.IsOk ? "状态：检测完成，结果 OK" : "状态：检测完成，结果 NG");
        }
        catch (Exception ex)
        {
            StopAutoRun();
            SetBusy(false, "状态：检测失败");
            MessageBox.Show(this, ex.Message, "检测失败", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void StartAutoRun()
    {
        _autoTimer.Start();
        _statusLabel.Text = "状态：虚拟产线自动运行中";
    }

    private void StopAutoRun()
    {
        _autoTimer.Stop();
        _statusLabel.Text = "状态：已停止仿真";
    }

    private void SetBusy(bool isBusy, string status)
    {
        _isBusy = isBusy;
        _statusLabel.Text = status;
        _initializeButton.Enabled = !isBusy;
        _runOnceButton.Enabled = !isBusy;
        _autoRunButton.Enabled = !isBusy;
    }

    private void UpdateStatistics()
    {
        var total = _okCount + _ngCount;
        var yield = total == 0 ? 0 : (double)_okCount / total * 100;
        _totalLabel.Text = total.ToString();
        _okLabel.Text = _okCount.ToString();
        _ngLabel.Text = _ngCount.ToString();
        _yieldLabel.Text = $"{yield:0.00}%";
    }

    private void RefreshRecordGrid()
    {
        _recordBindingSource.DataSource = _records
            .Take(50)
            .Select(InspectionRecordView.FromRecord)
            .ToArray();
    }

    private static IReadOnlyList<ImageFrame> CreateVirtualFrames()
    {
        return
        [
            new ImageFrame("Frame_OK_001", [1, 2, 3], 640, 480, DateTimeOffset.Now, "SMT_OK_001"),
            new ImageFrame("Frame_OK_002", [1, 2, 3], 640, 480, DateTimeOffset.Now, "Battery_OK_002"),
            new ImageFrame("Frame_NG_001", [1, 2, 3], 640, 480, DateTimeOffset.Now, "SMT_NG_001"),
            new ImageFrame("Frame_OK_003", [1, 2, 3], 640, 480, DateTimeOffset.Now, "Plastic_OK_003")
        ];
    }

    private void SetCameraImage(string text, Color background, bool isOk)
    {
        var oldImage = _cameraPicture.Image;
        _cameraPicture.Image = BuildFrameBitmap(text, background, isOk);
        oldImage?.Dispose();
    }

    private static Bitmap BuildFrameBitmap(string text, Color background, bool isOk)
    {
        var bitmap = new Bitmap(640, 420);
        using var graphics = Graphics.FromImage(bitmap);
        graphics.Clear(background);
        using var titleFont = new Font("Microsoft YaHei UI", 24, FontStyle.Bold);
        using var bodyFont = new Font("Microsoft YaHei UI", 14, FontStyle.Regular);
        using var pen = new Pen(Color.White, 4);
        using var brush = new SolidBrush(Color.White);
        graphics.DrawRectangle(pen, 28, 28, 584, 300);
        graphics.DrawString(isOk ? "OK" : "NG", titleFont, brush, 48, 48);
        graphics.DrawString(text, bodyFont, brush, 48, 120);
        graphics.DrawString($"虚拟相机时间：{DateTime.Now:HH:mm:ss}", bodyFont, brush, 48, 210);
        return bitmap;
    }

    private static void AddMetric(TableLayoutPanel panel, int row, string caption, Label valueLabel)
    {
        panel.Controls.Add(new Label
        {
            Text = caption,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft
        }, 0, row);

        valueLabel.Dock = DockStyle.Fill;
        valueLabel.TextAlign = ContentAlignment.MiddleLeft;
        valueLabel.Font = new Font("Microsoft YaHei UI", 13, FontStyle.Bold);
        panel.Controls.Add(valueLabel, 1, row);
    }

    private static void ConfigureButton(Button button, string text)
    {
        button.Text = text;
        button.Dock = DockStyle.Fill;
        button.Margin = new Padding(6);
    }

    private async Task DisposeProductionLineAsync()
    {
        if (_productionLine is null)
        {
            return;
        }

        await _productionLine.DisposeAsync();
        _productionLine = null;
    }
}

/// <summary>
/// 表格显示模型。
/// </summary>
internal sealed class InspectionRecordView
{
    public string TraceId { get; init; } = string.Empty;

    public string FrameId { get; init; } = string.Empty;

    public string Result { get; init; } = string.Empty;

    public int DefectCode { get; init; }

    public int CycleTimeMs { get; init; }

    public string Message { get; init; } = string.Empty;

    public string CreatedAt { get; init; } = string.Empty;

    public static InspectionRecordView FromRecord(InspectionRecord record)
    {
        return new InspectionRecordView
        {
            TraceId = record.TraceId,
            FrameId = record.FrameId,
            Result = record.IsOk ? "OK" : "NG",
            DefectCode = record.DefectCode,
            CycleTimeMs = record.CycleTimeMilliseconds,
            Message = record.Message,
            CreatedAt = record.CreatedAt.ToString("yyyy-MM-dd HH:mm:ss")
        };
    }
}

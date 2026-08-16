namespace Module3.Light.WinForms;

public partial class Form1 : Form
{
    private readonly BindingSource _records = new();
    private Label _totalLabel = null!;

    public Form1()
    {
        InitializeComponent();
        BuildLayout();
    }

    private void BuildLayout()
    {
        Text = "Module3_UIAuthAlarm - Demo_Light 简易版";
        Width = 1180;
        Height = 720;
        BackColor = Color.FromArgb(24, 32, 40);

        var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4, Padding = new Padding(10) };
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 62));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 70));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 38));
        Controls.Add(root);

        root.Controls.Add(new Label
        {
            Dock = DockStyle.Fill,
            Text = "单账号简易登录：Light 版本仅保留基础画面、产量和记录展示；RBAC、审计、独立报警管理已关闭。",
            ForeColor = Color.White,
            Font = new Font("Microsoft YaHei UI", 11, FontStyle.Bold),
            TextAlign = ContentAlignment.MiddleLeft
        }, 0, 0);

        root.Controls.Add(new Label
        {
            Dock = DockStyle.Fill,
            Text = "CAMERA LIVE\nLight single station preview",
            BackColor = Color.Black,
            ForeColor = Color.Lime,
            TextAlign = ContentAlignment.MiddleCenter,
            Font = new Font("Consolas", 26, FontStyle.Bold),
            BorderStyle = BorderStyle.FixedSingle
        }, 0, 1);

        var buttons = new FlowLayoutPanel { Dock = DockStyle.Fill };
        _totalLabel = new Label
        {
            Text = "总产量：0",
            Width = 180,
            Height = 46,
            ForeColor = Color.White,
            BackColor = Color.FromArgb(30, 70, 92),
            TextAlign = ContentAlignment.MiddleCenter,
            Font = new Font("Microsoft YaHei UI", 12, FontStyle.Bold)
        };
        var addOk = new Button { Text = "模拟OK检测", Width = 130, Height = 42 };
        addOk.Click += (_, _) => AddRecord("OK");
        var addNg = new Button { Text = "模拟NG检测", Width = 130, Height = 42 };
        addNg.Click += (_, _) => AddRecord("NG");
        buttons.Controls.AddRange([_totalLabel, addOk, addNg]);
        root.Controls.Add(buttons, 0, 2);

        var grid = new DataGridView
        {
            Dock = DockStyle.Fill,
            ReadOnly = true,
            AutoGenerateColumns = true,
            AllowUserToAddRows = false,
            DataSource = _records
        };
        root.Controls.Add(grid, 0, 3);
    }

    private void AddRecord(string result)
    {
        var list = _records.DataSource as List<LightRecord> ?? [];
        list.Insert(0, new LightRecord(DateTime.Now, "ST01", result));
        _records.DataSource = null;
        _records.DataSource = list;
        _totalLabel.Text = $"总产量：{list.Count}";
    }

    private sealed record LightRecord(DateTime Time, string Station, string Result);
}

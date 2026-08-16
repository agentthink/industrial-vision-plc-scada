using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Windows;
using System.Windows.Input;
using DataStorage.VersionControl;

namespace DataStorage.Wpf;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        DataContext = new MainWindowViewModel();
    }
}

public sealed class MainWindowViewModel : INotifyPropertyChanged
{
    private readonly VersionFeatureService _featureService = new();
    private VersionOption _selectedVersionOption = new(DemoVersion.Standard, "标准版");

    public MainWindowViewModel()
    {
        ReloadCommand = new RelayCommand(_ => Reload());
        Reload();
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public IReadOnlyList<VersionOption> Versions { get; } =
    [
        new(DemoVersion.Light, "轻量版"),
        new(DemoVersion.Standard, "标准版"),
        new(DemoVersion.HighEnd, "高端版")
    ];

    public VersionOption SelectedVersionOption
    {
        get => _selectedVersionOption;
        set
        {
            if (_selectedVersionOption.Version == value.Version)
            {
                return;
            }

            _selectedVersionOption = value;
            OnChanged(nameof(SelectedVersionOption));
            Reload();
        }
    }

    public ObservableCollection<string> FeatureLines { get; } = [];

    public ObservableCollection<string> LogLines { get; } = [];

    public ICommand ReloadCommand { get; }

    public string RuntimeInfo { get; private set; } = "";

    public string WebDashboardUrl { get; private set; } = "";

    private void Reload()
    {
        var root = Path.Combine(AppContext.BaseDirectory, "Runtime");
        var config = DataStorageRuntimeConfigFactory.CreateDefault(root, SelectedVersionOption.Version);
        var feature = _featureService.Resolve(SelectedVersionOption.Version);

        FeatureLines.Clear();
        FeatureLines.Add($"本地数据库存储：{OnOff(feature.EnableSQLite)}");
        FeatureLines.Add($"关系数据库切换：{OnOff(feature.EnableMySQL)}");
        FeatureLines.Add($"自动备份：{OnOff(feature.EnableAutoBackup)}");
        FeatureLines.Add($"完整报表：{OnOff(feature.EnableFullReports)}");
        FeatureLines.Add($"柏拉图分析：{OnOff(feature.EnablePareto)}");
        FeatureLines.Add($"生产系统上报：{OnOff(feature.EnableMes)}");
        FeatureLines.Add($"定时表格导出：{OnOff(feature.EnableExcelScheduleExport)}");
        FeatureLines.Add($"局域网页看板：{OnOff(feature.EnableWebDashboard)}");

        RuntimeInfo = $"本地数据库路径：{config.SqlitePath}\n备份目录：{config.BackupPath}\n生产系统接口：{config.MesEndpoint}";
        WebDashboardUrl = feature.EnableWebDashboard ? config.WebDashboardUrl : "当前版本未启用";
        LogLines.Insert(0, $"{DateTime.Now:HH:mm:ss} 已加载{SelectedVersionOption.DisplayName}功能开关。");

        OnChanged(nameof(RuntimeInfo));
        OnChanged(nameof(RuntimeInfo));
        OnChanged(nameof(WebDashboardUrl));
    }
    private static string OnOff(bool value) => value ? "启用" : "关闭";

    private void OnChanged(string name) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}

public sealed record VersionOption(DemoVersion Version, string DisplayName);

public sealed class RelayCommand : ICommand
{
    private readonly Action<object?> _execute;

    public RelayCommand(Action<object?> execute)
    {
        _execute = execute;
    }

    public event EventHandler? CanExecuteChanged
    {
        add { }
        remove { }
    }

    public bool CanExecute(object? parameter) => true;

    public void Execute(object? parameter) => _execute(parameter);
}

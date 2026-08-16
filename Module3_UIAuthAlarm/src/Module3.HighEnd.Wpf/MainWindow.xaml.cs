using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows;
using System.Windows.Data;
using Common.Alarm;
using Common.Auth;
using Common.Log;

namespace Module3.HighEnd.Wpf;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        DataContext = HighEndDashboardViewModel.CreateDemo();
    }
}

public sealed class HighEndDashboardViewModel
{
    public string TopAlarm { get; init; } = "";

    public string TotalText { get; init; } = "";

    public string OkText { get; init; } = "";

    public string NgText { get; init; } = "";

    public string YieldText { get; init; } = "";

    public ObservableCollection<string> AlarmMessages { get; } = [];

    public static HighEndDashboardViewModel CreateDemo()
    {
        var auditRepository = new InMemoryAuditLogRepository();
        var auditService = new AuditService(auditRepository);
        var alarmRepository = new InMemoryAlarmRepository();
        var notifier = new InMemoryAlarmNotifier();
        var alarmService = new AlarmService(alarmRepository, notifier, auditService);
        var simulation = new FaultSimulationService(alarmService);
        var hasher = new BCryptPasswordHasher();
        var admin = SeedUsers.Create(hasher).Single(x => x.Role == Module3Role.Administrator);
        var cameraAlarm = simulation.TriggerAsync(FaultSimulationScene.CameraOffline, "ST02", admin.Account).GetAwaiter().GetResult();

        return new HighEndDashboardViewModel
        {
            TopAlarm = $"[{cameraAlarm.Severity}] {cameraAlarm.StationCode} {cameraAlarm.Message}",
            TotalText = "总产量\n12,860",
            OkText = "OK数量\n12,420",
            NgText = "NG数量\n440",
            YieldText = "实时良率\n96.58%",
            AlarmMessages =
            {
                $"{DateTime.Now:HH:mm:ss} {cameraAlarm.AlarmCode} {cameraAlarm.Message}",
                "远程报警推送接口预留：/api/module3/alarms",
                "网页报表入口预留：/reports/module3"
            }
        };
    }
}

public sealed class ScaleValueConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is not double actual || !double.TryParse(parameter?.ToString(), out var design) || design <= 0)
        {
            return 1d;
        }

        return Math.Max(0.65d, Math.Min(1.35d, actual / design));
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => Binding.DoNothing;
}

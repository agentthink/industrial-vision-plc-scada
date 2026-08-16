using System.Windows;
using VisionPLC.DemoHighEnd.Wpf.ViewModels;

namespace VisionPLC.DemoHighEnd.Wpf;

/// <summary>
/// 主窗口，仅负责绑定 ViewModel。
/// </summary>
public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        DataContext = new MainViewModel();
    }

    private void CloseButton_Click(object sender, RoutedEventArgs e)
    {
        Close();
    }
}

using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using FairTask.WpfApp.ViewModels;

namespace FairTask.WpfApp;

public partial class MainWindow : Window
{
    private bool _darkMode;

    public MainWindow()
    {
        InitializeComponent();
        DataContext = new MainViewModel();
        SetTheme(false);
    }

    private void WindowDrag(object sender, MouseButtonEventArgs e)
    {
        if (e.LeftButton == MouseButtonState.Pressed) DragMove();
    }

    private void OpenParentTaskEdit(object sender, MouseButtonEventArgs e)
    {
        if (DataContext is MainViewModel viewModel) viewModel.OpenParentTaskEditCommand.Execute(null);
    }

    private void MinimizeWindow(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;
    private void CloseWindow(object sender, RoutedEventArgs e) => Close();

    private void ToggleTheme(object sender, RoutedEventArgs e)
    {
        _darkMode = !_darkMode;
        SetTheme(_darkMode);
    }

    private void SetTheme(bool dark)
    {
        Resources["WindowBrush"] = new SolidColorBrush((Color)ColorConverter.ConvertFromString(dark ? "#151515" : "#F6F6F8"));
        Resources["PanelBrush"] = new SolidColorBrush((Color)ColorConverter.ConvertFromString(dark ? "#222224" : "#FFFFFF"));
        Resources["SurfaceBrush"] = new SolidColorBrush((Color)ColorConverter.ConvertFromString(dark ? "#2D2D30" : "#F1F1F4"));
        Resources["TextBrush"] = new SolidColorBrush((Color)ColorConverter.ConvertFromString(dark ? "#F5F5F7" : "#17171A"));
        Resources["MutedBrush"] = new SolidColorBrush((Color)ColorConverter.ConvertFromString(dark ? "#A7A7AD" : "#777780"));
        Resources["BorderBrush"] = new SolidColorBrush((Color)ColorConverter.ConvertFromString(dark ? "#38383B" : "#E5E5EA"));
    }
}

using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using FairTask.Core.Models;
using FairTask.WpfApp.Properties;
using FairTask.WpfApp.ViewModels;

namespace FairTask.WpfApp;

public partial class MainWindow : Window
{
    private bool _darkMode;

    public MainWindow()
    {
        InitializeComponent();
        var viewModel = new MainViewModel();
        viewModel.ThemeChanged += dark => SetTheme(dark);
        DataContext = viewModel;
        _darkMode = viewModel.DefaultDarkTheme;
        SetTheme(_darkMode);
    }

    private void WindowDrag(object sender, MouseButtonEventArgs e)
    {
        if (e.LeftButton == MouseButtonState.Pressed) DragMove();
    }

    private void OpenParentTaskEdit(object sender, MouseButtonEventArgs e)
    {
        if (DataContext is MainViewModel viewModel) viewModel.OpenParentTaskEditCommand.Execute(null);
    }

    private void TaskDetailsDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (e.ClickCount != 2) return;
        if (sender is FrameworkElement { DataContext: ProjectTask task } && DataContext is MainViewModel viewModel)
            viewModel.OpenTaskDetails(task);
    }

    private void MemberRowClick(object sender, MouseButtonEventArgs e)
    {
        if (sender is FrameworkElement { DataContext: GroupMember member } && DataContext is MainViewModel viewModel)
            viewModel.ToggleMemberFilter(member);
    }

    private void TaskStatusBadgeClick(object sender, MouseButtonEventArgs e)
    {
        if (sender is FrameworkElement { DataContext: ProjectTask task } && DataContext is MainViewModel viewModel)
            viewModel.CycleTaskStatus(task);
    }

    private Border? _resizeTarget;
    private Point _resizeStartPoint;
    private double _resizeStartWidth;
    private double _resizeStartHeight;

    private void ResizeGrip_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (sender is not FrameworkElement grip) return;
        _resizeTarget = ParentTaskEditDialog;
        _resizeStartPoint = e.GetPosition(null);
        _resizeStartWidth = ParentTaskEditDialog.ActualWidth;
        _resizeStartHeight = ParentTaskEditDialog.ActualHeight;
        grip.CaptureMouse();
        e.Handled = true;
    }

    private void ResizeGrip_MouseMove(object sender, MouseEventArgs e)
    {
        if (_resizeTarget is null) return;
        var delta = e.GetPosition(null) - _resizeStartPoint;
        _resizeTarget.Width = Math.Clamp(_resizeStartWidth + delta.X, _resizeTarget.MinWidth, _resizeTarget.MaxWidth);
        _resizeTarget.Height = Math.Clamp(_resizeStartHeight + delta.Y, _resizeTarget.MinHeight, _resizeTarget.MaxHeight);
    }

    private void ResizeGrip_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (_resizeTarget is null) return;
        ((FrameworkElement)sender).ReleaseMouseCapture();
        _resizeTarget = null;
        e.Handled = true;
    }

    private const int WM_GETMINMAXINFO = 0x0024;

    [StructLayout(LayoutKind.Sequential)]
    private struct POINT { public int x; public int y; }

    [StructLayout(LayoutKind.Sequential)]
    private struct MINMAXINFO
    {
        public POINT ptReserved;
        public POINT ptMaxSize;
        public POINT ptMaxPosition;
        public POINT ptMinTrackSize;
        public POINT ptMaxTrackSize;
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        var handle = new WindowInteropHelper(this).Handle;
        HwndSource.FromHwnd(handle)?.AddHook(WmGetMinMaxInfo);
    }

    /// <summary>
    /// Piirates maksimeeritud akna tööala piiresse, ei jää akna alumine
    /// osa ülesande riba taha. Kuna sõnum märgitakse kohandatuks, rakendame
    /// ka akna miinimum- ja maksimumsuurused ise, muidu kaotaks akna
    /// MinWidth/MinHeight piirang võime vähendada akna sisu kohalt väiksemaks.
    /// </summary>
    private IntPtr WmGetMinMaxInfo(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == WM_GETMINMAXINFO)
        {
            var info = Marshal.PtrToStructure<MINMAXINFO>(lParam);
            var workArea = SystemParameters.WorkArea;
            info.ptMaxPosition.x = (int)workArea.Left;
            info.ptMaxPosition.y = (int)workArea.Top;
            info.ptMaxSize.x = (int)workArea.Width;
            info.ptMaxSize.y = (int)workArea.Height;

            // WPF rakendab Miinimum-/maksimumsuuruseid selle sõnumi kaudu;
            // koheldes sõnumi ise taastame piirangud käsitsi.
            var scale = (PresentationSource.FromVisual(this) as HwndSource)?.CompositionTarget?.TransformToDevice.M11 ?? 1.0;
            info.ptMinTrackSize.x = (int)Math.Ceiling(MinWidth * scale);
            info.ptMinTrackSize.y = (int)Math.Ceiling(MinHeight * scale);
            if (!double.IsPositiveInfinity(MaxWidth))
                info.ptMaxTrackSize.x = (int)Math.Floor(MaxWidth * scale);
            if (!double.IsPositiveInfinity(MaxHeight))
                info.ptMaxTrackSize.y = (int)Math.Floor(MaxHeight * scale);

            Marshal.StructureToPtr(info, lParam, true);
            handled = true;
        }
        return IntPtr.Zero;
    }

    /// <summary>
    /// Maksimeerimisel eemaldame nurga ümardamise ja raami, et akna servad
    /// ei sulaks ülesande ribaga kokku.
    /// </summary>
    protected override void OnStateChanged(EventArgs e)
    {
        base.OnStateChanged(e);
        var maximized = WindowState == WindowState.Maximized;
        RootBorder.CornerRadius = new CornerRadius(maximized ? 0 : 20);
        RootBorder.BorderThickness = new Thickness(maximized ? 0 : 1);
    }

    private void MinimizeWindow(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;
    private void CloseWindow(object sender, RoutedEventArgs e) => Close();

    private void ToggleTheme(object sender, RoutedEventArgs e)
    {
        _darkMode = !_darkMode;
        if (DataContext is MainViewModel viewModel)
            viewModel.SaveThemePreference(_darkMode);
        else
            SetTheme(_darkMode);
    }

    private void ApiKeyBox_PasswordChanged(object sender, RoutedEventArgs e)
    {
        if (sender is PasswordBox box && DataContext is MainViewModel viewModel)
            viewModel.SettingsApiKeyInput = box.Password;
    }

    private void ToggleApiKeyVisibility(object sender, RoutedEventArgs e)
    {
        if (DataContext is not MainViewModel viewModel) return;
        viewModel.IsApiKeyVisible = !viewModel.IsApiKeyVisible;
        // Hoia varjatud väli alati võtmega sünkis.
        ApiKeyBox.Password = viewModel.SettingsApiKeyInput;
        if (sender is Button button)
            button.Content = viewModel.IsApiKeyVisible ? Strings.HideApiKeyButton : Strings.ShowApiKeyButton;
    }

    private void SettingsArea_IsVisibleChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (sender is not Grid { Visibility: Visibility.Visible }) return;
        if (DataContext is not MainViewModel viewModel) return;
        ApiKeyBox.Password = viewModel.SettingsApiKeyInput;
        ToggleApiKeyButton.Content = Strings.ShowApiKeyButton;
    }

    private void SelectLightThemeClick(object sender, RoutedEventArgs e)
    {
        if (DataContext is MainViewModel viewModel) viewModel.SettingsThemeIndex = 0;
    }

    private void SelectDarkThemeClick(object sender, RoutedEventArgs e)
    {
        if (DataContext is MainViewModel viewModel) viewModel.SettingsThemeIndex = 1;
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

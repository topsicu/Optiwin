using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using Optiwin.App.ViewModels;

namespace Optiwin.App.Views;

public partial class MainWindow : Window
{
    private const int WmGetMinMaxInfo = 0x0024;
    private const uint MonitorDefaultToNearest = 0x00000002;

    private bool _hasInitializedIndicator;

    public MainWindowViewModel ViewModel { get; }

    public MainWindow(MainWindowViewModel viewModel)
    {
        ViewModel = viewModel;
        DataContext = viewModel;
        InitializeComponent();

        SourceInitialized += OnSourceInitialized;
        StateChanged += OnWindowStateChanged;
        SizeChanged += (_, _) => UpdateOuterClip();
        Loaded += (_, _) =>
        {
            UpdateOuterClip();
            ScheduleNavIndicatorUpdate(animate: false);
        };
        NavItemsHost.SizeChanged += (_, _) => ScheduleNavIndicatorUpdate(animate: false);
        viewModel.PropertyChanged += OnViewModelPropertyChanged;
    }

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(MainWindowViewModel.SelectedTab))
        {
            ScheduleNavIndicatorUpdate(animate: _hasInitializedIndicator);
        }
        else if (e.PropertyName == nameof(MainWindowViewModel.CurrentView))
        {
            PlayPageTransition();
        }
    }

    private void PlayPageTransition()
    {
        var fade = new DoubleAnimation(0.0, 1.0, TimeSpan.FromMilliseconds(175))
        {
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
        };
        var slide = new DoubleAnimation(8.0, 0.0, TimeSpan.FromMilliseconds(175))
        {
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
        };

        MainContentPresenter.BeginAnimation(OpacityProperty, fade);
        MainContentTransform.BeginAnimation(TranslateTransform.YProperty, slide);
    }

    private void ScheduleNavIndicatorUpdate(bool animate)
    {
        Dispatcher.BeginInvoke(DispatcherPriority.Loaded, () => UpdateNavIndicator(animate));
    }

    private void UpdateNavIndicator(bool animate)
    {
        var selected = ViewModel.SelectedTab;
        if (selected is null || !IsLoaded)
        {
            return;
        }

        var targetButton = FindButtonForTab(NavItemsHost, selected);
        if (targetButton is null || targetButton.ActualWidth <= 0 || targetButton.ActualHeight <= 0)
        {
            return;
        }

        var topLeft = targetButton.TransformToVisual(NavItemsHost).Transform(new Point(0, 0));
        var targetX = topLeft.X;
        var targetW = targetButton.ActualWidth;
        var targetH = targetButton.ActualHeight;
        var targetY = topLeft.Y;

        Canvas.SetTop(ActiveNavIndicator, targetY);
        ActiveNavIndicator.Height = targetH;

        if (!animate || ActiveNavIndicator.Opacity < 0.1)
        {
            ActiveNavIndicator.BeginAnimation(Canvas.LeftProperty, null);
            ActiveNavIndicator.BeginAnimation(WidthProperty, null);
            Canvas.SetLeft(ActiveNavIndicator, targetX);
            ActiveNavIndicator.Width = targetW;
            ActiveNavIndicator.Opacity = 1.0;
            _hasInitializedIndicator = true;
            return;
        }

        var spring = new BackEase { EasingMode = EasingMode.EaseOut, Amplitude = 0.22 };
        var duration = TimeSpan.FromMilliseconds(280);

        var leftAnim = new DoubleAnimation(targetX, duration) { EasingFunction = spring };
        var widthAnim = new DoubleAnimation(targetW, duration) { EasingFunction = spring };

        ActiveNavIndicator.BeginAnimation(Canvas.LeftProperty, leftAnim);
        ActiveNavIndicator.BeginAnimation(WidthProperty, widthAnim);
        ActiveNavIndicator.Opacity = 1.0;
    }

    private static Button? FindButtonForTab(DependencyObject parent, SidebarTabItem targetTab)
    {
        var count = VisualTreeHelper.GetChildrenCount(parent);
        for (var i = 0; i < count; i++)
        {
            var child = VisualTreeHelper.GetChild(parent, i);
            if (child is Button btn && ReferenceEquals(btn.CommandParameter, targetTab))
            {
                return btn;
            }

            var nested = FindButtonForTab(child, targetTab);
            if (nested is not null)
            {
                return nested;
            }
        }

        return null;
    }

    private void OnSourceInitialized(object? sender, EventArgs e)
    {
        var handle = new WindowInteropHelper(this).Handle;
        HwndSource.FromHwnd(handle)?.AddHook(WindowProc);
    }

    private void OnWindowStateChanged(object? sender, EventArgs e)
    {
        if (WindowState == WindowState.Maximized)
        {
            WindowOuterBorder.Margin = new Thickness(0);
            WindowOuterBorder.CornerRadius = new CornerRadius(0);
        }
        else
        {
            WindowOuterBorder.Margin = new Thickness(10);
            WindowOuterBorder.CornerRadius = new CornerRadius(14);
        }

        UpdateOuterClip();
    }

    private void UpdateOuterClip()
    {
        var w = WindowClippedRoot.ActualWidth;
        var h = WindowClippedRoot.ActualHeight;
        if (w <= 0 || h <= 0) return;

        var r = WindowState == WindowState.Maximized ? 0.0 : 14.0;
        WindowClippedRoot.Clip = new RectangleGeometry(new Rect(0, 0, w, h), r, r);
    }

    private void TopBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ClickCount == 2)
        {
            ToggleMaximize();
        }
        else if (e.ButtonState == MouseButtonState.Pressed)
        {
            DragMove();
        }
    }

    private void Close_Click(object sender, RoutedEventArgs e) => Close();

    private void Minimize_Click(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;

    private void Maximize_Click(object sender, RoutedEventArgs e) => ToggleMaximize();

    private void ToggleMaximize() =>
        WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;

    private static IntPtr WindowProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == WmGetMinMaxInfo)
        {
            WmGetMinMaxInfoHandler(hwnd, lParam);
            handled = true;
        }
        return IntPtr.Zero;
    }

    private static void WmGetMinMaxInfoHandler(IntPtr hwnd, IntPtr lParam)
    {
        var mmi = Marshal.PtrToStructure<MinMaxInfo>(lParam);
        var monitor = MonitorFromWindow(hwnd, MonitorDefaultToNearest);

        if (monitor != IntPtr.Zero)
        {
            var monitorInfo = new MonitorInfo { cbSize = Marshal.SizeOf<MonitorInfo>() };
            if (GetMonitorInfoW(monitor, ref monitorInfo))
            {
                var workArea = monitorInfo.rcWork;
                var monitorArea = monitorInfo.rcMonitor;
                mmi.ptMaxPosition.x = Math.Abs(workArea.left - monitorArea.left);
                mmi.ptMaxPosition.y = Math.Abs(workArea.top - monitorArea.top);
                mmi.ptMaxSize.x = Math.Abs(workArea.right - workArea.left);
                mmi.ptMaxSize.y = Math.Abs(workArea.bottom - workArea.top);
            }
        }

        Marshal.StructureToPtr(mmi, lParam, true);
    }

    [DllImport("user32.dll")]
    private static extern IntPtr MonitorFromWindow(IntPtr hwnd, uint dwFlags);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetMonitorInfoW(IntPtr hMonitor, ref MonitorInfo lpmi);

    [StructLayout(LayoutKind.Sequential)]
    private struct PointNative
    {
        public int x;
        public int y;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MinMaxInfo
    {
        public PointNative ptReserved;
        public PointNative ptMaxSize;
        public PointNative ptMaxPosition;
        public PointNative ptMinTrackSize;
        public PointNative ptMaxTrackSize;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct RectNative
    {
        public int left;
        public int top;
        public int right;
        public int bottom;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct MonitorInfo
    {
        public int cbSize;
        public RectNative rcMonitor;
        public RectNative rcWork;
        public uint dwFlags;
    }
}

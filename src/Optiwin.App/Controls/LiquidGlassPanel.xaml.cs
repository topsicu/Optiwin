using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Animation;
using Optiwin.App.Resources;

namespace Optiwin.App.Controls;

[ContentProperty(nameof(GlassContent))]
public partial class LiquidGlassPanel : UserControl
{
    public static readonly DependencyProperty BackdropTargetProperty =
        DependencyProperty.Register(
            nameof(BackdropTarget),
            typeof(Visual),
            typeof(LiquidGlassPanel),
            new PropertyMetadata(null, OnVisualLayoutPropertyChanged));

    public static readonly DependencyProperty GlassCornerRadiusProperty =
        DependencyProperty.Register(
            nameof(GlassCornerRadius),
            typeof(CornerRadius),
            typeof(LiquidGlassPanel),
            new PropertyMetadata(new CornerRadius(24), OnVisualLayoutPropertyChanged));

    public static readonly DependencyProperty BlurRadiusProperty =
        DependencyProperty.Register(
            nameof(BlurRadius),
            typeof(double),
            typeof(LiquidGlassPanel),
            new PropertyMetadata(24.0));

    public static readonly DependencyProperty GlassContentProperty =
        DependencyProperty.Register(
            nameof(GlassContent),
            typeof(object),
            typeof(LiquidGlassPanel),
            new PropertyMetadata(null));

    public Visual? BackdropTarget
    {
        get => (Visual?)GetValue(BackdropTargetProperty);
        set => SetValue(BackdropTargetProperty, value);
    }

    public CornerRadius GlassCornerRadius
    {
        get => (CornerRadius)GetValue(GlassCornerRadiusProperty);
        set => SetValue(GlassCornerRadiusProperty, value);
    }

    public double BlurRadius
    {
        get => (double)GetValue(BlurRadiusProperty);
        set => SetValue(BlurRadiusProperty, value);
    }

    public object? GlassContent
    {
        get => GetValue(GlassContentProperty);
        set => SetValue(GlassContentProperty, value);
    }

    public LiquidGlassPanel()
    {
        InitializeComponent();
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
        SizeChanged += (_, _) => UpdateGlassGeometryAndBackdrop();
        LayoutUpdated += OnPanelLayoutUpdated;
        MouseMove += OnPanelMouseMove;
        MouseEnter += OnPanelMouseEnter;
        MouseLeave += OnPanelMouseLeave;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        ThemeManager.ThemeChanged += OnThemeChanged;
        GlassShader.IsDarkMode = ThemeManager.IsDarkTheme ? 1.0 : 0.0;
        UpdateGlassGeometryAndBackdrop();
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        ThemeManager.ThemeChanged -= OnThemeChanged;
    }

    private void OnThemeChanged(bool isDark)
    {
        GlassShader.IsDarkMode = isDark ? 1.0 : 0.0;
    }

    private static void OnVisualLayoutPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is LiquidGlassPanel panel)
        {
            panel.UpdateGlassGeometryAndBackdrop();
        }
    }

    private void OnPanelLayoutUpdated(object? sender, EventArgs e)
    {
        if (IsVisible && BackdropTarget is not null)
        {
            UpdateBackdropViewbox();
        }
    }

    private void UpdateGlassGeometryAndBackdrop()
    {
        if (ActualWidth > 0 && ActualHeight > 0)
        {
            var r = Math.Min(GlassCornerRadius.TopLeft, Math.Min(ActualWidth, ActualHeight) / 2.0);
            ClippedSurface.Clip = new RectangleGeometry(new Rect(0, 0, ActualWidth, ActualHeight), r, r);
            GlassShader.Size = new Point(ActualWidth, ActualHeight);
            GlassShader.CornerRadius = r;
        }

        UpdateBackdropViewbox();
    }

    private void UpdateBackdropViewbox()
    {
        if (BackdropTarget is null || ActualWidth <= 0 || ActualHeight <= 0)
        {
            return;
        }

        try
        {
            if (PresentationSource.FromVisual(this) is null || PresentationSource.FromVisual(BackdropTarget) is null)
            {
                return;
            }

            var transform = TransformToVisual(BackdropTarget);
            var topLeft = transform.Transform(new Point(0, 0));

            var rect = new Rect(topLeft.X, topLeft.Y, ActualWidth, ActualHeight);
            if (BackdropBrush.Viewbox != rect)
            {
                BackdropBrush.Viewbox = rect;
            }
        }
        catch
        {
            // Visual tree may be mid-detach during tab or theme switch
        }
    }

    private void OnPanelMouseEnter(object sender, MouseEventArgs e)
    {
        var anim = new DoubleAnimation(1.0, TimeSpan.FromMilliseconds(180));
        GlassShader.BeginAnimation(LiquidGlassShaderEffect.HoverAmountProperty, anim);
    }

    private void OnPanelMouseLeave(object sender, MouseEventArgs e)
    {
        var anim = new DoubleAnimation(0.0, TimeSpan.FromMilliseconds(260));
        GlassShader.BeginAnimation(LiquidGlassShaderEffect.HoverAmountProperty, anim);
    }

    private void OnPanelMouseMove(object sender, MouseEventArgs e)
    {
        if (ActualWidth <= 0 || ActualHeight <= 0) return;

        var pos = e.GetPosition(this);
        GlassShader.MousePos = new Point(
            Math.Clamp(pos.X / ActualWidth, 0.0, 1.0),
            Math.Clamp(pos.Y / ActualHeight, 0.0, 1.0));
    }
}

using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace Optiwin.App.Controls;

[ContentProperty(nameof(GlassContent))]
public partial class LiquidGlassPanel : UserControl
{
    private const double Overscan = 24.0;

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
            new PropertyMetadata(24.0, OnBlurRadiusChanged));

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
        Loaded += (_, _) => UpdateGlassGeometryAndBackdrop();
        SizeChanged += (_, _) => UpdateGlassGeometryAndBackdrop();
        LayoutUpdated += OnPanelLayoutUpdated;
        MouseMove += OnPanelMouseMove;
        MouseEnter += OnPanelMouseEnter;
        MouseLeave += OnPanelMouseLeave;
    }

    private static void OnVisualLayoutPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is LiquidGlassPanel panel)
        {
            panel.UpdateGlassGeometryAndBackdrop();
        }
    }

    private static void OnBlurRadiusChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is LiquidGlassPanel panel && e.NewValue is double radius)
        {
            panel.BackdropBlur.Radius = Math.Max(0, radius);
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

            // Slight 2% convex lens magnification around the sampled area
            var rawW = ActualWidth + Overscan * 2;
            var rawH = ActualHeight + Overscan * 2;
            var zoomInsetW = rawW * 0.015;
            var zoomInsetH = rawH * 0.015;

            var rect = new Rect(
                topLeft.X - Overscan + zoomInsetW,
                topLeft.Y - Overscan + zoomInsetH,
                Math.Max(1, rawW - zoomInsetW * 2),
                Math.Max(1, rawH - zoomInsetH * 2));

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
        var fadeIn = new DoubleAnimation(1.0, TimeSpan.FromMilliseconds(180));
        SpecularOverlay.BeginAnimation(OpacityProperty, fadeIn);
    }

    private void OnPanelMouseLeave(object sender, MouseEventArgs e)
    {
        var fadeOut = new DoubleAnimation(0.0, TimeSpan.FromMilliseconds(260));
        SpecularOverlay.BeginAnimation(OpacityProperty, fadeOut);
    }

    private void OnPanelMouseMove(object sender, MouseEventArgs e)
    {
        if (ActualWidth <= 0 || ActualHeight <= 0) return;

        var pos = e.GetPosition(this);
        var rel = new Point(
            Math.Clamp(pos.X / ActualWidth, 0.0, 1.0),
            Math.Clamp(pos.Y / ActualHeight, 0.0, 1.0));

        SpecularBrush.Center = rel;
        SpecularBrush.GradientOrigin = rel;
    }
}

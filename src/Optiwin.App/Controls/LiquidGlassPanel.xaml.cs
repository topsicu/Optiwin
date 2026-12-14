using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Media3D;
using Optiwin.App.Resources;

namespace Optiwin.App.Controls;

[ContentProperty(nameof(GlassContent))]
public partial class LiquidGlassPanel : UserControl
{
    private const double ShadowPad = 20.0;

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
            new PropertyMetadata(24.0, OnShaderParameterChanged));

    public static readonly DependencyProperty RefractionProperty =
        DependencyProperty.Register(
            nameof(Refraction),
            typeof(double),
            typeof(LiquidGlassPanel),
            new PropertyMetadata(0.69, OnShaderParameterChanged));

    public static readonly DependencyProperty ChromAberrationProperty =
        DependencyProperty.Register(
            nameof(ChromAberration),
            typeof(double),
            typeof(LiquidGlassPanel),
            new PropertyMetadata(0.05, OnShaderParameterChanged));

    public static readonly DependencyProperty BlurAmountProperty =
        DependencyProperty.Register(
            nameof(BlurAmount),
            typeof(double),
            typeof(LiquidGlassPanel),
            new PropertyMetadata(0.42, OnShaderParameterChanged));

    public static readonly DependencyProperty FresnelProperty =
        DependencyProperty.Register(
            nameof(Fresnel),
            typeof(double),
            typeof(LiquidGlassPanel),
            new PropertyMetadata(1.0, OnShaderParameterChanged));

    public static readonly DependencyProperty EdgeHighlightProperty =
        DependencyProperty.Register(
            nameof(EdgeHighlight),
            typeof(double),
            typeof(LiquidGlassPanel),
            new PropertyMetadata(0.05, OnShaderParameterChanged));

    public static readonly DependencyProperty ZRadiusProperty =
        DependencyProperty.Register(
            nameof(ZRadius),
            typeof(double),
            typeof(LiquidGlassPanel),
            new PropertyMetadata(40.0, OnShaderParameterChanged));

    public static readonly DependencyProperty BevelModeProperty =
        DependencyProperty.Register(
            nameof(BevelMode),
            typeof(double),
            typeof(LiquidGlassPanel),
            new PropertyMetadata(0.0, OnShaderParameterChanged));

    public static readonly DependencyProperty GlassContentProperty =
        DependencyProperty.Register(
            nameof(GlassContent),
            typeof(object),
            typeof(LiquidGlassPanel),
            new PropertyMetadata(null));

    private double _hoverAmount;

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

    public double Refraction
    {
        get => (double)GetValue(RefractionProperty);
        set => SetValue(RefractionProperty, value);
    }

    public double ChromAberration
    {
        get => (double)GetValue(ChromAberrationProperty);
        set => SetValue(ChromAberrationProperty, value);
    }

    public double BlurAmount
    {
        get => (double)GetValue(BlurAmountProperty);
        set => SetValue(BlurAmountProperty, value);
    }

    public double Fresnel
    {
        get => (double)GetValue(FresnelProperty);
        set => SetValue(FresnelProperty, value);
    }

    public double EdgeHighlight
    {
        get => (double)GetValue(EdgeHighlightProperty);
        set => SetValue(EdgeHighlightProperty, value);
    }

    public double ZRadius
    {
        get => (double)GetValue(ZRadiusProperty);
        set => SetValue(ZRadiusProperty, value);
    }

    public double BevelMode
    {
        get => (double)GetValue(BevelModeProperty);
        set => SetValue(BevelModeProperty, value);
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
        SizeChanged += (_, _) => UpdateShaderAndBackdrop();
        LayoutUpdated += OnPanelLayoutUpdated;
        MouseEnter += (_, _) =>
        {
            _hoverAmount = 1.0;
            UpdateShaderUniforms();
        };
        MouseLeave += (_, _) =>
        {
            _hoverAmount = 0.0;
            UpdateShaderUniforms();
        };
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        ThemeManager.ThemeChanged += OnThemeChanged;
        ThemeManager.AppearanceChanged += OnAppearanceChanged;
        UpdateShaderAndBackdrop();
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        ThemeManager.ThemeChanged -= OnThemeChanged;
        ThemeManager.AppearanceChanged -= OnAppearanceChanged;
    }

    private void OnThemeChanged(bool isDark) => UpdateShaderUniforms();

    private void OnAppearanceChanged() => UpdateShaderUniforms();

    private static void OnVisualLayoutPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is LiquidGlassPanel panel)
        {
            panel.UpdateShaderAndBackdrop();
        }
    }

    private static void OnShaderParameterChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is LiquidGlassPanel panel)
        {
            panel.UpdateShaderUniforms();
        }
    }

    private void OnPanelLayoutUpdated(object? sender, EventArgs e)
    {
        if (IsVisible && BackdropTarget is not null)
        {
            UpdateBackdropViewbox();
        }
    }

    private void UpdateShaderAndBackdrop()
    {
        UpdateShaderUniforms();
        UpdateBackdropViewbox();
    }

    private void UpdateShaderUniforms()
    {
        var w = Math.Max(ActualWidth, 2.0);
        var h = Math.Max(ActualHeight, 2.0);
        var r = Math.Min(GlassCornerRadius.TopLeft, Math.Min(w, h) * 0.5);
        var isDark = ThemeManager.IsDarkTheme;
        var glass = ThemeManager.CurrentGlassSettings;

        GlassShader.Size = new Point(w, h);
        GlassShader.GeometryParams = new Point4D(r, ZRadius, ShadowPad, BevelMode);
        GlassShader.OpticsParams = new Point4D(glass.Refraction, glass.ChromAberration, glass.BlurAmount, Fresnel);

        // Dark mode keeps deep smoked darkness driven by user setting; Light mode keeps bright crystal clarity
        var brightness = isDark ? -glass.Darkness : 0.04;
        var specular = isDark ? 0.04 : 0.02;
        var tint = isDark ? 0.08 : 0.12;
        GlassShader.LightingParams = new Point4D(EdgeHighlight, specular, brightness, tint);

        GlassShader.ShadowColorParams = new Point4D(isDark ? 0.34 : 0.22, 10.0, 2.0, 0.0);
        GlassShader.StateParams = new Point4D(1.0, isDark ? 1.0 : 0.0, _hoverAmount, 0.0);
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

            var rect = new Rect(
                topLeft.X - ShadowPad,
                topLeft.Y - ShadowPad,
                ActualWidth + ShadowPad * 2.0,
                ActualHeight + ShadowPad * 2.0);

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
}

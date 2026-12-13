using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Media.Media3D;

namespace Optiwin.App.Controls;

public sealed class LiquidGlassShaderEffect : ShaderEffect
{
    private static readonly PixelShader CompiledShader = new()
    {
        UriSource = new Uri("pack://application:,,,/Optiwin;component/Shaders/LiquidGlass.ps", UriKind.Absolute)
    };

    public static readonly DependencyProperty InputProperty =
        RegisterPixelShaderSamplerProperty(nameof(Input), typeof(LiquidGlassShaderEffect), 0);

    public static readonly DependencyProperty SizeProperty =
        DependencyProperty.Register(
            nameof(Size),
            typeof(Point),
            typeof(LiquidGlassShaderEffect),
            new UIPropertyMetadata(new Point(320, 48), PixelShaderConstantCallback(0)));

    public static readonly DependencyProperty GeometryParamsProperty =
        DependencyProperty.Register(
            nameof(GeometryParams),
            typeof(Point4D),
            typeof(LiquidGlassShaderEffect),
            new UIPropertyMetadata(new Point4D(24, 40, 20, 0), PixelShaderConstantCallback(1)));

    public static readonly DependencyProperty OpticsParamsProperty =
        DependencyProperty.Register(
            nameof(OpticsParams),
            typeof(Point4D),
            typeof(LiquidGlassShaderEffect),
            new UIPropertyMetadata(new Point4D(0.69, 0.05, 0.22, 1.0), PixelShaderConstantCallback(2)));

    public static readonly DependencyProperty LightingParamsProperty =
        DependencyProperty.Register(
            nameof(LightingParams),
            typeof(Point4D),
            typeof(LiquidGlassShaderEffect),
            new UIPropertyMetadata(new Point4D(0.05, 0.0, -0.28, 0.0), PixelShaderConstantCallback(3)));

    public static readonly DependencyProperty ShadowColorParamsProperty =
        DependencyProperty.Register(
            nameof(ShadowColorParams),
            typeof(Point4D),
            typeof(LiquidGlassShaderEffect),
            new UIPropertyMetadata(new Point4D(0.32, 10.0, 2.0, 0.0), PixelShaderConstantCallback(4)));

    public static readonly DependencyProperty StateParamsProperty =
        DependencyProperty.Register(
            nameof(StateParams),
            typeof(Point4D),
            typeof(LiquidGlassShaderEffect),
            new UIPropertyMetadata(new Point4D(1.0, 1.0, 0.0, 0.0), PixelShaderConstantCallback(5)));

    public Brush Input
    {
        get => (Brush)GetValue(InputProperty);
        set => SetValue(InputProperty, value);
    }

    public Point Size
    {
        get => (Point)GetValue(SizeProperty);
        set => SetValue(SizeProperty, value);
    }

    public Point4D GeometryParams
    {
        get => (Point4D)GetValue(GeometryParamsProperty);
        set => SetValue(GeometryParamsProperty, value);
    }

    public Point4D OpticsParams
    {
        get => (Point4D)GetValue(OpticsParamsProperty);
        set => SetValue(OpticsParamsProperty, value);
    }

    public Point4D LightingParams
    {
        get => (Point4D)GetValue(LightingParamsProperty);
        set => SetValue(LightingParamsProperty, value);
    }

    public Point4D ShadowColorParams
    {
        get => (Point4D)GetValue(ShadowColorParamsProperty);
        set => SetValue(ShadowColorParamsProperty, value);
    }

    public Point4D StateParams
    {
        get => (Point4D)GetValue(StateParamsProperty);
        set => SetValue(StateParamsProperty, value);
    }

    public LiquidGlassShaderEffect()
    {
        PixelShader = CompiledShader;
        UpdateShaderValue(InputProperty);
        UpdateShaderValue(SizeProperty);
        UpdateShaderValue(GeometryParamsProperty);
        UpdateShaderValue(OpticsParamsProperty);
        UpdateShaderValue(LightingParamsProperty);
        UpdateShaderValue(ShadowColorParamsProperty);
        UpdateShaderValue(StateParamsProperty);
    }
}

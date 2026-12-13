using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Effects;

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
            new UIPropertyMetadata(new Point(300, 48), PixelShaderConstantCallback(0)));

    public static readonly DependencyProperty MousePosProperty =
        DependencyProperty.Register(
            nameof(MousePos),
            typeof(Point),
            typeof(LiquidGlassShaderEffect),
            new UIPropertyMetadata(new Point(0.5, 0.5), PixelShaderConstantCallback(1)));

    public static readonly DependencyProperty CornerRadiusProperty =
        DependencyProperty.Register(
            nameof(CornerRadius),
            typeof(double),
            typeof(LiquidGlassShaderEffect),
            new UIPropertyMetadata(24.0, PixelShaderConstantCallback(2)));

    public static readonly DependencyProperty IsDarkModeProperty =
        DependencyProperty.Register(
            nameof(IsDarkMode),
            typeof(double),
            typeof(LiquidGlassShaderEffect),
            new UIPropertyMetadata(1.0, PixelShaderConstantCallback(3)));

    public static readonly DependencyProperty HoverAmountProperty =
        DependencyProperty.Register(
            nameof(HoverAmount),
            typeof(double),
            typeof(LiquidGlassShaderEffect),
            new UIPropertyMetadata(0.0, PixelShaderConstantCallback(4)));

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

    public Point MousePos
    {
        get => (Point)GetValue(MousePosProperty);
        set => SetValue(MousePosProperty, value);
    }

    public double CornerRadius
    {
        get => (double)GetValue(CornerRadiusProperty);
        set => SetValue(CornerRadiusProperty, value);
    }

    public double IsDarkMode
    {
        get => (double)GetValue(IsDarkModeProperty);
        set => SetValue(IsDarkModeProperty, value);
    }

    public double HoverAmount
    {
        get => (double)GetValue(HoverAmountProperty);
        set => SetValue(HoverAmountProperty, value);
    }

    public LiquidGlassShaderEffect()
    {
        PixelShader = CompiledShader;
        UpdateShaderValue(InputProperty);
        UpdateShaderValue(SizeProperty);
        UpdateShaderValue(MousePosProperty);
        UpdateShaderValue(CornerRadiusProperty);
        UpdateShaderValue(IsDarkModeProperty);
        UpdateShaderValue(HoverAmountProperty);
    }
}

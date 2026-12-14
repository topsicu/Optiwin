using System.Windows;
using System.Windows.Media;
using Optiwin.Core.Storage;
using Wpf.Ui.Appearance;

namespace Optiwin.App.Resources;

public sealed record GlassAppearanceOptions(
    double BlurAmount,
    double Refraction,
    double Darkness,
    double ChromAberration)
{
    public static GlassAppearanceOptions Smoked => new(0.42, 0.69, 0.30, 0.05);
    public static GlassAppearanceOptions Clear => new(0.08, 0.85, 0.14, 0.07);
    public static GlassAppearanceOptions Frosted => new(0.55, 0.55, 0.24, 0.04);

    public static GlassAppearanceOptions FromPreset(string? preset) => preset?.Trim().ToLowerInvariant() switch
    {
        "clear" => Clear,
        "frosted" => Frosted,
        _ => Smoked
    };
}

public sealed record AccentOption(
    string Key,
    string DisplayName,
    Color PrimaryColor,
    Color Orb1Color,
    Color Orb2Color);

public static class ThemeManager
{
    private const string DarkGlassUri = "Resources/GlassThemeDark.xaml";
    private const string LightGlassUri = "Resources/GlassThemeLight.xaml";

    public static IReadOnlyList<AccentOption> AccentOptions { get; } =
    [
        new("Blue", "Apple Blue", Color.FromRgb(0x3B, 0x82, 0xF6), Color.FromRgb(0x3B, 0x82, 0xF6), Color.FromRgb(0x8B, 0x5C, 0xF6)),
        new("Violet", "Violet", Color.FromRgb(0x8B, 0x5C, 0xF6), Color.FromRgb(0x8B, 0x5C, 0xF6), Color.FromRgb(0xEC, 0x48, 0x99)),
        new("Emerald", "Emerald", Color.FromRgb(0x10, 0xB9, 0x81), Color.FromRgb(0x10, 0xB9, 0x81), Color.FromRgb(0x06, 0xB6, 0xD4)),
        new("Amber", "Amber", Color.FromRgb(0xF5, 0x9E, 0x0B), Color.FromRgb(0xF5, 0x9E, 0x0B), Color.FromRgb(0xEF, 0x44, 0x44)),
        new("Rose", "Rose", Color.FromRgb(0xF4, 0x3F, 0x5E), Color.FromRgb(0xF4, 0x3F, 0x5E), Color.FromRgb(0xA8, 0x55, 0xF7)),
        new("Monochrome", "Monochrome", Color.FromRgb(0x94, 0xA3, 0xB8), Color.FromRgb(0x64, 0x74, 0x8B), Color.FromRgb(0x94, 0xA3, 0xB8))
    ];

    public static bool IsDarkTheme { get; private set; } = true;
    public static string CurrentAccentKey { get; private set; } = "Blue";
    public static GlassAppearanceOptions CurrentGlassSettings { get; private set; } = GlassAppearanceOptions.Smoked;

    public static event Action<bool>? ThemeChanged;
    public static event Action? AppearanceChanged;

    public static void ApplyAll(AppSettings settings)
    {
        CurrentGlassSettings = new GlassAppearanceOptions(
            Math.Clamp(settings.GlassBlurAmount, 0.0, 1.0),
            Math.Clamp(settings.GlassRefraction, 0.0, 1.4),
            Math.Clamp(settings.GlassDarkness, 0.0, 0.55),
            Math.Clamp(settings.GlassChromAberration, 0.0, 0.20));

        CurrentAccentKey = string.IsNullOrWhiteSpace(settings.AccentColorKey) ? "Blue" : settings.AccentColorKey;
        ApplyThemeCore(settings.IsDarkTheme, notify: false);
        ApplyAccentCore(CurrentAccentKey, notify: false);

        ThemeChanged?.Invoke(IsDarkTheme);
        AppearanceChanged?.Invoke();
    }

    public static void ApplyTheme(bool isDark)
    {
        ApplyThemeCore(isDark, notify: true);
        ApplyAccentCore(CurrentAccentKey, notify: true);
    }

    public static void ApplyAccent(string accentKey)
    {
        ApplyAccentCore(accentKey, notify: true);
    }

    public static void ApplyGlass(GlassAppearanceOptions options)
    {
        CurrentGlassSettings = new GlassAppearanceOptions(
            Math.Clamp(options.BlurAmount, 0.0, 1.0),
            Math.Clamp(options.Refraction, 0.0, 1.4),
            Math.Clamp(options.Darkness, 0.0, 0.55),
            Math.Clamp(options.ChromAberration, 0.0, 0.20));

        AppearanceChanged?.Invoke();
    }

    private static void ApplyThemeCore(bool isDark, bool notify)
    {
        IsDarkTheme = isDark;
        ApplicationThemeManager.Apply(isDark ? ApplicationTheme.Dark : ApplicationTheme.Light);

        var app = Application.Current;
        if (app is not null)
        {
            var merged = app.Resources.MergedDictionaries;
            var existing = merged.FirstOrDefault(d =>
                d.Source is not null &&
                (d.Source.OriginalString.EndsWith(DarkGlassUri, StringComparison.OrdinalIgnoreCase) ||
                 d.Source.OriginalString.EndsWith(LightGlassUri, StringComparison.OrdinalIgnoreCase)));

            var target = new ResourceDictionary
            {
                Source = new Uri(isDark ? DarkGlassUri : LightGlassUri, UriKind.Relative)
            };

            if (existing is not null)
            {
                var index = merged.IndexOf(existing);
                merged[index] = target;
            }
            else
            {
                merged.Add(target);
            }
        }

        if (notify)
        {
            ThemeChanged?.Invoke(isDark);
            AppearanceChanged?.Invoke();
        }
    }

    private static void ApplyAccentCore(string accentKey, bool notify)
    {
        var option = AccentOptions.FirstOrDefault(a => string.Equals(a.Key, accentKey, StringComparison.OrdinalIgnoreCase))
                     ?? AccentOptions[0];
        CurrentAccentKey = option.Key;

        var appTheme = IsDarkTheme ? ApplicationTheme.Dark : ApplicationTheme.Light;
        ApplicationAccentColorManager.Apply(option.PrimaryColor, appTheme, false);

        var app = Application.Current;
        if (app is not null)
        {
            app.Resources["AccentPrimaryBrush"] = new SolidColorBrush(option.PrimaryColor);
            app.Resources["AccentSoftBrush"] = new SolidColorBrush(
                Color.FromArgb(IsDarkTheme ? (byte)0x38 : (byte)0x26, option.PrimaryColor.R, option.PrimaryColor.G, option.PrimaryColor.B));

            app.Resources["AmbientOrb1Brush"] = BuildOrbBrush(option.Orb1Color, IsDarkTheme ? (byte)0x1C : (byte)0x26, IsDarkTheme ? (byte)0x08 : (byte)0x0F);
            app.Resources["AmbientOrb2Brush"] = BuildOrbBrush(option.Orb2Color, IsDarkTheme ? (byte)0x18 : (byte)0x20, IsDarkTheme ? (byte)0x06 : (byte)0x0C);
        }

        if (notify)
        {
            AppearanceChanged?.Invoke();
        }
    }

    private static RadialGradientBrush BuildOrbBrush(Color baseColor, byte centerAlpha, byte midAlpha)
    {
        return new RadialGradientBrush
        {
            Center = new Point(0.5, 0.5),
            GradientOrigin = new Point(0.5, 0.5),
            RadiusX = 0.5,
            RadiusY = 0.5,
            GradientStops =
            [
                new GradientStop(Color.FromArgb(centerAlpha, baseColor.R, baseColor.G, baseColor.B), 0.0),
                new GradientStop(Color.FromArgb(midAlpha, baseColor.R, baseColor.G, baseColor.B), 0.45),
                new GradientStop(Color.FromArgb(0x00, 0x00, 0x00, 0x00), 1.0)
            ]
        };
    }
}

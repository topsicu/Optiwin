using System.Windows;
using Wpf.Ui.Appearance;

namespace Optiwin.App.Resources;

public static class ThemeManager
{
    private const string DarkGlassUri = "Resources/GlassThemeDark.xaml";
    private const string LightGlassUri = "Resources/GlassThemeLight.xaml";

    public static bool IsDarkTheme { get; private set; } = true;
    public static event Action<bool>? ThemeChanged;

    public static void ApplyTheme(bool isDark)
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

        ThemeChanged?.Invoke(isDark);
    }
}

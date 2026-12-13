using System.Windows;
using Wpf.Ui.Appearance;

namespace Optiwin.App.Resources;

public static class ThemeManager
{
    private const string DarkGlassUri = "Resources/GlassThemeDark.xaml";
    private const string LightGlassUri = "Resources/GlassThemeLight.xaml";

    public static void ApplyTheme(bool isDark)
    {
        ApplicationThemeManager.Apply(isDark ? ApplicationTheme.Dark : ApplicationTheme.Light);

        var app = Application.Current;
        if (app is null) return;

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
}

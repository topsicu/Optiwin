using Optiwin.Core.Storage;
using Xunit;

namespace Optiwin.Core.Tests;

public class SettingsStoreTests : IDisposable
{
    private readonly string _tempRoot = Path.Combine(Path.GetTempPath(), $"optiwin-settings-test-{Guid.NewGuid():N}");

    [Fact]
    public void SaveAndLoad_RoundTripsThemeAccentAndGlassSettings()
    {
        var paths = new AppDataPaths(_tempRoot);
        var store = new SettingsStore(paths);

        var expected = new AppSettings
        {
            IsDarkTheme = false,
            DefaultCreateRestorePoint = true,
            AccentColorKey = "Emerald",
            GlassPreset = "Custom",
            GlassBlurAmount = 0.52,
            GlassRefraction = 0.85,
            GlassDarkness = 0.22,
            GlassChromAberration = 0.08
        };

        store.Save(expected);
        var actual = store.Load();

        Assert.False(actual.IsDarkTheme);
        Assert.True(actual.DefaultCreateRestorePoint);
        Assert.Equal("Emerald", actual.AccentColorKey);
        Assert.Equal("Custom", actual.GlassPreset);
        Assert.Equal(0.52, actual.GlassBlurAmount, 3);
        Assert.Equal(0.85, actual.GlassRefraction, 3);
        Assert.Equal(0.22, actual.GlassDarkness, 3);
        Assert.Equal(0.08, actual.GlassChromAberration, 3);
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempRoot))
        {
            Directory.Delete(_tempRoot, recursive: true);
        }
    }
}

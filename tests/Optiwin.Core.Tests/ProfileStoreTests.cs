using Optiwin.Core.Models;
using Optiwin.Core.Storage;
using Xunit;

namespace Optiwin.Core.Tests;

public class ProfileStoreTests : IDisposable
{
    private readonly string _tempRoot = Path.Combine(Path.GetTempPath(), $"optiwin-prof-test-{Guid.NewGuid():N}");

    [Fact]
    public void ExportAndImport_PreservesTweakStatesAndOptions()
    {
        var paths = new AppDataPaths(_tempRoot);
        var store = new ProfileStore(paths);
        var filePath = Path.Combine(_tempRoot, "my-profile.json");

        var profile = new PresetProfile
        {
            Id = "custom-1",
            Name = "My Gaming Profile",
            Description = "Custom test",
            TargetEdition = WindowsEdition.Windows11,
            TweakStates = new() { ["perf-ultimate-power"] = true, ["net-dns-preset"] = true },
            OptionValues = new() { ["net-dns-preset"] = "cloudflare" }
        };

        store.Export(profile, filePath);
        var imported = store.Import(filePath);

        Assert.Equal("My Gaming Profile", imported.Name);
        Assert.Equal(WindowsEdition.Windows11, imported.TargetEdition);
        Assert.True(imported.TweakStates["perf-ultimate-power"]);
        Assert.Equal("cloudflare", imported.OptionValues["net-dns-preset"]);
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempRoot))
        {
            Directory.Delete(_tempRoot, recursive: true);
        }
    }
}

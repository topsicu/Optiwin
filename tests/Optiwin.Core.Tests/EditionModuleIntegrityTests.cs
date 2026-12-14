using Optiwin.Core.Editions;
using Optiwin.Core.Editions.Win10;
using Optiwin.Core.Editions.Win11;
using Optiwin.Core.Models;
using Xunit;

namespace Optiwin.Core.Tests;

public class EditionModuleIntegrityTests
{
    public static IEnumerable<object[]> Modules() =>
    [
        [new Win10EditionModule()],
        [new Win11EditionModule()]
    ];

    [Theory]
    [MemberData(nameof(Modules))]
    public void EditionModule_HasValidUniqueTweaksAcrossAllEightCategories(IWindowsEditionModule module)
    {
        var tweaks = module.GetTweaks();
        Assert.NotEmpty(tweaks);

        // Unique IDs
        var ids = tweaks.Select(t => t.Id).ToList();
        Assert.Equal(ids.Count, ids.Distinct(StringComparer.OrdinalIgnoreCase).Count());

        // All 8 categories populated
        foreach (var cat in Enum.GetValues<TweakCategory>())
        {
            Assert.Contains(tweaks, t => t.Category == cat);
        }

        // Every tweak has complete metadata and actions
        foreach (var tweak in tweaks)
        {
            Assert.False(string.IsNullOrWhiteSpace(tweak.Id));
            Assert.False(string.IsNullOrWhiteSpace(tweak.Name));
            Assert.False(string.IsNullOrWhiteSpace(tweak.Description));
            Assert.False(string.IsNullOrWhiteSpace(tweak.TechnicalDetails));
            Assert.NotEmpty(tweak.Actions);
        }
    }

    [Theory]
    [MemberData(nameof(Modules))]
    public void EditionModule_AllBuiltInPresetsReferenceValidTweaks(IWindowsEditionModule module)
    {
        var validIds = module.GetTweaks().Select(t => t.Id).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var presets = module.GetBuiltInPresets();

        Assert.Equal(3, presets.Count);
        foreach (var preset in presets)
        {
            Assert.Equal(module.Edition, preset.TargetEdition);
            Assert.NotEmpty(preset.TweakStates);
            foreach (var tweakId in preset.TweakStates.Keys)
            {
                Assert.Contains(tweakId, validIds);
            }
        }
    }

    [Fact]
    public void EditionModules_KeepOsSpecificTweaksStrictlySeparated()
    {
        var win10Ids = new Win10EditionModule().GetTweaks().Select(t => t.Id).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var win11Ids = new Win11EditionModule().GetTweaks().Select(t => t.Id).ToHashSet(StringComparer.OrdinalIgnoreCase);

        Assert.Contains("priv-win10-cortana", win10Ids);
        Assert.DoesNotContain("priv-win10-cortana", win11Ids);
        Assert.DoesNotContain("ui-win10-news-interests", win11Ids);

        Assert.Contains("ui-win11-classic-context", win11Ids);
        Assert.DoesNotContain("ui-win11-classic-context", win10Ids);
        Assert.DoesNotContain("priv-win11-recall", win10Ids);

        string[] sharedGamingIds =
        [
            "perf-disable-mpo",
            "perf-usb-selective-suspend",
            "perf-disable-fast-startup",
            "perf-mmcss-gaming",
            "perf-audio-low-latency"
        ];

        foreach (var id in sharedGamingIds)
        {
            Assert.Contains(id, win10Ids);
            Assert.Contains(id, win11Ids);
        }
    }
}

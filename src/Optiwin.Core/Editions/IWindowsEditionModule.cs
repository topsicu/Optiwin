using Optiwin.Core.Models;

namespace Optiwin.Core.Editions;

public interface IWindowsEditionModule
{
    WindowsEdition Edition { get; }
    string EditionDisplayName { get; }
    IReadOnlyList<TweakDefinition> GetTweaks();
    IReadOnlyList<CleanupTarget> GetCleanupTargets();
    IReadOnlyList<PresetProfile> GetBuiltInPresets();
}

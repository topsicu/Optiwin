namespace Optiwin.Core.Models;

public sealed class PresetProfile
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public WindowsEdition TargetEdition { get; set; }
    public Dictionary<string, bool> TweakStates { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    public Dictionary<string, string> OptionValues { get; set; } = new(StringComparer.OrdinalIgnoreCase);
}

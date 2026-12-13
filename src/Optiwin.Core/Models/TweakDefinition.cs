namespace Optiwin.Core.Models;

public sealed record TweakOptionChoice(string Key, string DisplayName);

public sealed record TweakDefinition
{
    public required string Id { get; init; }
    public required string Name { get; init; }
    public required string Description { get; init; }
    public required TweakCategory Category { get; init; }
    public required RiskLevel RiskLevel { get; init; }
    public required Reversibility Reversibility { get; init; }
    public RestartRequirement RestartRequirement { get; init; } = RestartRequirement.None;
    public required string TechnicalDetails { get; init; }
    public IReadOnlyList<TweakOptionChoice>? Options { get; init; }
    public string? DefaultOptionKey { get; init; }
    public required IReadOnlyList<ITweakAction> Actions { get; init; }
}

public sealed class TweakLiveState
{
    public required TweakDefinition Definition { get; init; }
    public bool IsCurrentlyApplied { get; set; }
    public bool DesiredApplied { get; set; }
    public string? CurrentOptionKey { get; set; }
    public string? DesiredOptionKey { get; set; }
    public bool IsPendingChange =>
        IsCurrentlyApplied != DesiredApplied ||
        !string.Equals(CurrentOptionKey, DesiredOptionKey, StringComparison.Ordinal);
}

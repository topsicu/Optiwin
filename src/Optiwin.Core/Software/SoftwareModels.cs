namespace Optiwin.Core.Software;

public enum SoftwareCategory
{
    Browsers,
    Gaming,
    Communication,
    Media,
    Utilities,
    DevRuntimes
}

public sealed record SoftwareAppDefinition(
    string WingetId,
    string Name,
    string Description,
    SoftwareCategory Category,
    string Tags = "");

public sealed record WingetPackageEntry(
    string Name,
    string Id,
    string Version,
    string? AvailableVersion = null,
    string? Source = null);

public sealed record WingetBatchResult(
    int Succeeded,
    int Failed,
    IReadOnlyList<string> FailedIds);

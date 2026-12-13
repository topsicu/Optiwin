namespace Optiwin.Core.Models;

public enum CleanupKind
{
    DirectoryContents,
    WindowsUpdateDownloadCache,
    ShaderCaches,
    ThumbnailCache,
    RecycleBin
}

public sealed record CleanupTarget
{
    public required string Id { get; init; }
    public required string Name { get; init; }
    public required string Description { get; init; }
    public required RiskLevel RiskLevel { get; init; }
    public required CleanupKind Kind { get; init; }
    public required IReadOnlyList<string> Paths { get; init; }
    public string? FilePattern { get; init; }
    public bool DefaultSelected { get; init; }
}

public sealed class CleanupScanResult
{
    public required CleanupTarget Target { get; init; }
    public long Bytes { get; set; }
    public int FileCount { get; set; }
    public bool IsSelected { get; set; }
}

public sealed record CleanupRunResult(
    string TargetId,
    string TargetName,
    long FreedBytes,
    int DeletedFiles,
    int SkippedLockedFiles);

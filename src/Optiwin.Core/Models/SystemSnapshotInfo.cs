namespace Optiwin.Core.Models;

public sealed record SystemSnapshotInfo
{
    public WindowsEdition Edition { get; init; }
    public string EditionDisplayName { get; init; } = string.Empty;
    public int BuildNumber { get; init; }
    public string DisplayVersion { get; init; } = string.Empty;
    public string ProductName { get; init; } = string.Empty;
    public string CpuName { get; init; } = "Detecting...";
    public double TotalRamGb { get; init; }
    public double AvailableRamGb { get; init; }
    public bool IsElevated { get; init; }
}

public sealed record LogEntry(
    DateTime Timestamp,
    LogSeverity Severity,
    string Source,
    string Message)
{
    public string FormattedLine =>
        $"{Timestamp:HH:mm:ss} [{Severity.ToString().ToUpperInvariant()}] [{Source}] {Message}";
}

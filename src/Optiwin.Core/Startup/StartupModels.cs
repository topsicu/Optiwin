using Microsoft.Win32;

namespace Optiwin.Core.Startup;

public enum StartupSourceKind
{
    RegistryCurrentUser,
    RegistryLocalMachine,
    RegistryWow6432,
    StartupFolderUser,
    StartupFolderCommon,
    ScheduledTaskLogon
}

public sealed class StartupEntry
{
    public required string Id { get; init; }
    public required string Name { get; init; }
    public required string Command { get; init; }
    public required string ExecutablePath { get; init; }
    public required StartupSourceKind Source { get; init; }
    public required string SourceDisplayName { get; init; }

    public RegistryHive Hive { get; init; }
    public string? RegistrySubKey { get; init; }
    public string? RegistryValueName { get; init; }
    public string? ApprovedSubKey { get; init; }
    public string? FilePath { get; init; }
    public string? TaskPath { get; init; }

    public bool IsEnabled { get; set; }
}

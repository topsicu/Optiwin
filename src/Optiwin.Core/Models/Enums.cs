namespace Optiwin.Core.Models;

public enum WindowsEdition
{
    Windows10,
    Windows11
}

public enum TweakCategory
{
    Bloatware,
    Privacy,
    Services,
    Network,
    Cleanup,
    Performance,
    UiExplorer,
    WindowsUpdate
}

public enum RiskLevel
{
    Safe,
    Moderate,
    Advanced
}

public enum Reversibility
{
    FullBackup,
    ReinstallViaStore,
    DestructiveCleanup
}

public enum RestartRequirement
{
    None,
    ExplorerRestart,
    SystemReboot
}

public enum LogSeverity
{
    Info,
    Success,
    Warning,
    Error
}

public enum ServiceStartType
{
    Automatic = 2,
    Manual = 3,
    Disabled = 4
}

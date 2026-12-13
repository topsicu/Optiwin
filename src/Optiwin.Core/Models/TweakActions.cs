using Microsoft.Win32;

namespace Optiwin.Core.Models;

public interface ITweakAction
{
}

public sealed record RegistryAction(
    RegistryHive Hive,
    string SubKey,
    string ValueName,
    object? EnabledValue,
    RegistryValueKind ValueKind,
    object? DisabledValue = null,
    bool DeleteOnDisable = false,
    bool DeleteOnEnable = false) : ITweakAction;

public sealed record RegistryKeyPresenceAction(
    RegistryHive Hive,
    string SubKey,
    string? DefaultValue = null) : ITweakAction;

public sealed record ServiceAction(
    string ServiceName,
    ServiceStartType EnabledStartType,
    ServiceStartType DefaultStartType,
    bool StopWhenDisabled = true) : ITweakAction;

public sealed record ScheduledTaskAction(
    string TaskPath,
    bool DisableWhenEnabled = true) : ITweakAction;

public sealed record AppxRemovalAction(
    string PackagePattern,
    string DisplayPackageName) : ITweakAction;

public sealed record OneDriveUninstallAction() : ITweakAction;

public sealed record PowerPlanAction() : ITweakAction;

public sealed record HibernationAction() : ITweakAction;

public sealed record DnsPresetAction() : ITweakAction;

public sealed record NagleAction() : ITweakAction;

public sealed record CommandAction(
    string EnableFileName,
    string EnableArguments,
    string? DisableFileName = null,
    string? DisableArguments = null) : ITweakAction;

public sealed record PauseWindowsUpdatesAction(int Days = 35) : ITweakAction;

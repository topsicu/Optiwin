using System.Globalization;
using Microsoft.Win32;
using Optiwin.Core.Detection;
using Optiwin.Core.Editions;
using Optiwin.Core.Models;
using Optiwin.Core.Storage;

namespace Optiwin.Core.Engine;

public sealed record BatchApplyResult(
    int TweaksAppliedCount,
    int CleanupTargetsRun,
    long TotalBytesFreed,
    BackupSnapshot? SavedSnapshot,
    RestartRequirement HighestRestartRequirement);

public sealed class OptimizationEngine
{
    private readonly AppLogger _logger;
    private readonly RegistryHelper _registry;
    private readonly ServiceHelper _services;
    private readonly ScheduledTaskHelper _tasks;
    private readonly AppxHelper _appx;
    private readonly NetworkHelper _network;
    private readonly PowerPlanHelper _power;
    private readonly CleanupEngine _cleanup;
    private readonly RestorePointService _restorePoints;
    private readonly BackupStore _backupStore;
    private readonly SystemInfoService _systemInfo;

    public OptimizationEngine(
        AppLogger logger,
        RegistryHelper registry,
        ServiceHelper services,
        ScheduledTaskHelper tasks,
        AppxHelper appx,
        NetworkHelper network,
        PowerPlanHelper power,
        CleanupEngine cleanup,
        RestorePointService restorePoints,
        BackupStore backupStore,
        SystemInfoService systemInfo)
    {
        _logger = logger;
        _registry = registry;
        _services = services;
        _tasks = tasks;
        _appx = appx;
        _network = network;
        _power = power;
        _cleanup = cleanup;
        _restorePoints = restorePoints;
        _backupStore = backupStore;
        _systemInfo = systemInfo;
    }

    public async Task<List<TweakLiveState>> ScanAllStatesAsync(
        IWindowsEditionModule edition,
        CancellationToken cancellationToken = default)
    {
        _logger.Info("Scanner", $"Scanning live Windows state for {edition.EditionDisplayName}...");

        await Task.WhenAll(
            _appx.RefreshCacheAsync(cancellationToken),
            _tasks.RefreshCacheAsync(cancellationToken)).ConfigureAwait(false);

        var isUltimatePower = await _power.IsHighOrUltimateActiveAsync(cancellationToken).ConfigureAwait(false);
        var (isCustomDns, detectedDnsKey) = _network.DetectCurrentDnsState();

        var states = new List<TweakLiveState>();
        foreach (var tweak in edition.GetTweaks())
        {
            cancellationToken.ThrowIfCancellationRequested();
            var (applied, optionKey) = EvaluateTweakState(tweak, isUltimatePower, isCustomDns, detectedDnsKey);
            states.Add(new TweakLiveState
            {
                Definition = tweak,
                IsCurrentlyApplied = applied,
                DesiredApplied = applied,
                CurrentOptionKey = optionKey,
                DesiredOptionKey = optionKey
            });
        }

        _logger.Success("Scanner", $"Scan complete: {states.Count} optimizations inspected.");
        return states;
    }

    public async Task<BatchApplyResult> ApplyBatchAsync(
        IReadOnlyList<TweakLiveState> pendingTweaks,
        IReadOnlyList<CleanupTarget> selectedCleanupTargets,
        bool createRestorePoint,
        IProgress<(int Current, int Total, string Label)>? progress = null,
        CancellationToken cancellationToken = default)
    {
        var sys = _systemInfo.GetSnapshot();
        var totalSteps = pendingTweaks.Count + (selectedCleanupTargets.Count > 0 ? 1 : 0);
        var step = 0;

        string? rpName = null;
        if (createRestorePoint && (pendingTweaks.Count > 0 || selectedCleanupTargets.Count > 0))
        {
            rpName = $"Optiwin_{DateTime.Now:yyyyMMdd_HHmmss}";
            progress?.Report((0, Math.Max(1, totalSteps), "Creating System Restore Point..."));
            await _restorePoints.CreateRestorePointAsync(rpName, cancellationToken).ConfigureAwait(false);
        }

        var snapshot = new BackupSnapshot
        {
            OsEdition = sys.Edition,
            OsBuild = sys.BuildNumber,
            RestorePointName = rpName
        };

        var highestRestart = RestartRequirement.None;
        var appliedCount = 0;

        foreach (var item in pendingTweaks)
        {
            cancellationToken.ThrowIfCancellationRequested();
            step++;
            progress?.Report((step, Math.Max(1, totalSteps), item.Definition.Name));
            _logger.Info("Apply", $"{(item.DesiredApplied ? "Enabling" : "Disabling")}: {item.Definition.Name}");

            try
            {
                await ExecuteTweakAsync(item.Definition, item.DesiredApplied, item.DesiredOptionKey, snapshot, cancellationToken)
                    .ConfigureAwait(false);
                appliedCount++;

                if ((int)item.Definition.RestartRequirement > (int)highestRestart)
                {
                    highestRestart = item.Definition.RestartRequirement;
                }
            }
            catch (Exception ex)
            {
                _logger.Error("Apply", $"Error applying '{item.Definition.Name}': {ex.Message}");
            }
        }

        long freedBytes = 0;
        if (selectedCleanupTargets.Count > 0)
        {
            step++;
            progress?.Report((step, Math.Max(1, totalSteps), "Running storage cleanup..."));
            var cleanResults = await _cleanup.CleanAsync(selectedCleanupTargets, cancellationToken).ConfigureAwait(false);
            freedBytes = cleanResults.Sum(r => r.FreedBytes);
        }

        BackupSnapshot? savedSnapshot = null;
        if (snapshot.Entries.Count > 0)
        {
            snapshot.AppliedTweakNames = pendingTweaks.Select(p => p.Definition.Name).ToList();
            var path = _backupStore.Save(snapshot);
            savedSnapshot = snapshot;
            _logger.Success("Backup", $"Saved JSON restore snapshot ({snapshot.Entries.Count} entries) -> {Path.GetFileName(path)}");
        }

        return new BatchApplyResult(
            appliedCount,
            selectedCleanupTargets.Count,
            freedBytes,
            savedSnapshot,
            highestRestart);
    }

    public async Task RestoreSnapshotAsync(BackupSnapshot snapshot, CancellationToken cancellationToken = default)
    {
        _logger.Info("Restore", $"Restoring snapshot '{snapshot.Id}' ({snapshot.Entries.Count} entries)...");

        // Restore in reverse order so dependent keys/services unwind cleanly
        for (var i = snapshot.Entries.Count - 1; i >= 0; i--)
        {
            cancellationToken.ThrowIfCancellationRequested();
            await RestoreEntryAsync(snapshot.Entries[i], cancellationToken).ConfigureAwait(false);
        }

        _logger.Success("Restore", $"Finished restoring snapshot '{snapshot.Id}'.");
    }

    public async Task RestoreEntryAsync(BackupEntry entry, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        try
        {
            switch (entry)
            {
                case RegistryBackupEntry reg:
                    _registry.RestoreValue(reg);
                    break;
                case RegistryKeyBackupEntry regKey:
                    _registry.RestoreKey(regKey);
                    break;
                case ServiceBackupEntry svc:
                    _services.Restore(svc);
                    break;
                case ScheduledTaskBackupEntry task:
                    await _tasks.RestoreAsync(task, cancellationToken).ConfigureAwait(false);
                    break;
                case PowerPlanBackupEntry power:
                    await _power.RestoreAsync(power, cancellationToken).ConfigureAwait(false);
                    break;
                case DnsBackupEntry dns:
                    await _network.RestoreDnsAsync(dns, cancellationToken).ConfigureAwait(false);
                    break;
            }
        }
        catch (Exception ex)
        {
            _logger.Error("Restore", $"Failed to restore entry ({entry.Summary}): {ex.Message}");
        }
    }

    private (bool Applied, string? OptionKey) EvaluateTweakState(
        TweakDefinition tweak,
        bool isUltimatePower,
        bool isCustomDns,
        string detectedDnsKey)
    {
        if (tweak.Actions.Count == 0)
        {
            return (false, tweak.DefaultOptionKey);
        }

        string? optionKey = tweak.DefaultOptionKey;
        var allApplied = true;

        foreach (var action in tweak.Actions)
        {
            bool actionApplied = action switch
            {
                RegistryAction reg => _registry.IsActionApplied(reg),
                RegistryKeyPresenceAction key => _registry.IsKeyPresent(key),
                ServiceAction svc => _services.IsActionApplied(svc),
                ScheduledTaskAction task => _tasks.IsActionApplied(task),
                AppxRemovalAction appx => _appx.IsRemoved(appx),
                OneDriveUninstallAction => _appx.IsOneDriveRemoved(),
                PowerPlanAction => isUltimatePower,
                HibernationAction => PowerPlanHelper.IsHibernationDisabled(),
                DnsPresetAction => EvaluateDns(isCustomDns, detectedDnsKey, ref optionKey),
                NagleAction => _network.IsNagleDisabled(),
                PauseWindowsUpdatesAction => IsWindowsUpdatePaused(),
                CommandAction => false, // One-shot actions (Flush DNS / Reset Winsock) always start unchecked
                _ => false
            };

            if (!actionApplied)
            {
                allApplied = false;
            }
        }

        return (allApplied, optionKey);
    }

    private static bool IsWindowsUpdatePaused()
    {
        try
        {
            using var baseKey = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64);
            using var key = baseKey.OpenSubKey(@"SOFTWARE\Microsoft\WindowsUpdate\UX\Settings", writable: false);
            var raw = key?.GetValue("PauseUpdatesExpiryTime")?.ToString();
            return DateTime.TryParse(raw, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out var expiry)
                   && expiry > DateTime.UtcNow;
        }
        catch
        {
            return false;
        }
    }

    private void ApplyPauseWindowsUpdates(int days, bool enable, BackupSnapshot snapshot)
    {
        var expiry = DateTime.UtcNow.AddDays(days).ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture);
        var action = new RegistryAction(
            RegistryHive.LocalMachine,
            @"SOFTWARE\Microsoft\WindowsUpdate\UX\Settings",
            "PauseUpdatesExpiryTime",
            expiry,
            RegistryValueKind.String,
            DeleteOnDisable: true);
        _registry.Apply(action, enable, snapshot);
    }

    private static bool EvaluateDns(bool isCustomDns, string detectedDnsKey, ref string? optionKey)
    {
        optionKey = detectedDnsKey;
        return isCustomDns;
    }

    private async Task ExecuteTweakAsync(
        TweakDefinition tweak,
        bool enable,
        string? optionKey,
        BackupSnapshot snapshot,
        CancellationToken cancellationToken)
    {
        foreach (var action in tweak.Actions)
        {
            switch (action)
            {
                case RegistryAction reg:
                    _registry.Apply(reg, enable, snapshot);
                    break;
                case RegistryKeyPresenceAction key:
                    _registry.ApplyKeyPresence(key, enable, snapshot);
                    break;
                case ServiceAction svc:
                    _services.Apply(svc, enable, snapshot);
                    break;
                case ScheduledTaskAction task:
                    await _tasks.ApplyAsync(task, enable, snapshot, cancellationToken).ConfigureAwait(false);
                    break;
                case AppxRemovalAction appx:
                    await _appx.RemoveAppxAsync(appx, enable, cancellationToken).ConfigureAwait(false);
                    break;
                case OneDriveUninstallAction:
                    await _appx.UninstallOneDriveAsync(enable, cancellationToken).ConfigureAwait(false);
                    break;
                case PowerPlanAction:
                    await _power.ApplyUltimatePerformanceAsync(enable, snapshot, cancellationToken).ConfigureAwait(false);
                    break;
                case HibernationAction:
                    await _power.SetHibernationDisabledAsync(enable, cancellationToken).ConfigureAwait(false);
                    break;
                case DnsPresetAction:
                    await _network.ApplyDnsPresetAsync(enable, optionKey, snapshot, cancellationToken).ConfigureAwait(false);
                    break;
                case NagleAction:
                    _network.ApplyNagle(enable, snapshot, _registry);
                    break;
                case PauseWindowsUpdatesAction pause:
                    ApplyPauseWindowsUpdates(pause.Days, enable, snapshot);
                    break;
                case CommandAction cmd:
                    if (enable)
                    {
                        var res = await ProcessRunner.RunAsync(cmd.EnableFileName, cmd.EnableArguments, cancellationToken: cancellationToken).ConfigureAwait(false);
                        _logger.Log(
                            res.ExitCode == 0 ? LogSeverity.Success : LogSeverity.Warning,
                            "Command",
                            $"{cmd.EnableFileName} {cmd.EnableArguments} -> exit {res.ExitCode}");
                    }
                    else if (!string.IsNullOrWhiteSpace(cmd.DisableFileName))
                    {
                        await ProcessRunner.RunAsync(cmd.DisableFileName, cmd.DisableArguments ?? string.Empty, cancellationToken: cancellationToken).ConfigureAwait(false);
                    }
                    break;
            }
        }
    }
}

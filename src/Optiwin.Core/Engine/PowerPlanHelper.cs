using System.Text.RegularExpressions;
using Microsoft.Win32;
using Optiwin.Core.Models;
using Optiwin.Core.Storage;

namespace Optiwin.Core.Engine;

public sealed partial class PowerPlanHelper
{
    public const string UltimatePerformanceGuid = "e9a42b02-d5df-448d-aa00-03f14749eb61";
    public const string HighPerformanceGuid = "8c5e7fda-e8bf-4a96-9a85-a6e23a8c635c";
    public const string BalancedGuid = "381b4222-f694-41f0-9685-ff5bb260df2e";

    private readonly AppLogger _logger;

    [GeneratedRegex(@"([0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12})")]
    private static partial Regex GuidRegex();

    public PowerPlanHelper(AppLogger logger)
    {
        _logger = logger;
    }

    public async Task<Guid?> GetActiveSchemeGuidAsync(CancellationToken cancellationToken = default)
    {
        var res = await ProcessRunner.RunAsync("powercfg.exe", "/getactivescheme", cancellationToken: cancellationToken).ConfigureAwait(false);
        if (res.ExitCode != 0)
        {
            return null;
        }

        var match = GuidRegex().Match(res.StdOut);
        return match.Success && Guid.TryParse(match.Groups[1].Value, out var guid) ? guid : null;
    }

    public async Task<bool> IsHighOrUltimateActiveAsync(CancellationToken cancellationToken = default)
    {
        var res = await ProcessRunner.RunAsync("powercfg.exe", "/getactivescheme", cancellationToken: cancellationToken).ConfigureAwait(false);
        if (res.ExitCode != 0)
        {
            return false;
        }

        return res.StdOut.Contains("Ultimate Performance", StringComparison.OrdinalIgnoreCase) ||
               res.StdOut.Contains(UltimatePerformanceGuid, StringComparison.OrdinalIgnoreCase);
    }

    public async Task ApplyUltimatePerformanceAsync(bool enable, BackupSnapshot snapshot, CancellationToken cancellationToken = default)
    {
        var current = await GetActiveSchemeGuidAsync(cancellationToken).ConfigureAwait(false);
        if (current is not null && !snapshot.Entries.OfType<PowerPlanBackupEntry>().Any())
        {
            snapshot.Entries.Add(new PowerPlanBackupEntry { OriginalSchemeGuid = current.Value });
        }

        if (!enable)
        {
            await ProcessRunner.RunAsync("powercfg.exe", $"/setactive {BalancedGuid}", cancellationToken: cancellationToken).ConfigureAwait(false);
            _logger.Success("Power", "Switched Power Plan -> Balanced");
            return;
        }

        var listRes = await ProcessRunner.RunAsync("powercfg.exe", "/list", cancellationToken: cancellationToken).ConfigureAwait(false);
        string? ultimateGuid = null;

        foreach (var line in listRes.StdOut.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries))
        {
            if (line.Contains("Ultimate Performance", StringComparison.OrdinalIgnoreCase))
            {
                var m = GuidRegex().Match(line);
                if (m.Success)
                {
                    ultimateGuid = m.Groups[1].Value;
                    break;
                }
            }
        }

        if (ultimateGuid is null)
        {
            var dupRes = await ProcessRunner.RunAsync("powercfg.exe", $"/duplicatescheme {UltimatePerformanceGuid}", cancellationToken: cancellationToken).ConfigureAwait(false);
            var m = GuidRegex().Match(dupRes.StdOut);
            if (dupRes.ExitCode == 0 && m.Success)
            {
                ultimateGuid = m.Groups[1].Value;
            }
        }

        if (ultimateGuid is not null)
        {
            var setRes = await ProcessRunner.RunAsync("powercfg.exe", $"/setactive {ultimateGuid}", cancellationToken: cancellationToken).ConfigureAwait(false);
            if (setRes.ExitCode == 0)
            {
                _logger.Success("Power", $"Activated Ultimate Performance power plan ({ultimateGuid})");
                return;
            }
        }

        await ProcessRunner.RunAsync("powercfg.exe", $"/setactive {HighPerformanceGuid}", cancellationToken: cancellationToken).ConfigureAwait(false);
        _logger.Success("Power", "Activated High Performance power plan (Ultimate unavailable on this SKU)");
    }

    public async Task RestoreAsync(PowerPlanBackupEntry entry, CancellationToken cancellationToken = default)
    {
        var res = await ProcessRunner.RunAsync("powercfg.exe", $"/setactive {entry.OriginalSchemeGuid}", cancellationToken: cancellationToken).ConfigureAwait(false);
        if (res.ExitCode == 0)
        {
            _logger.Success("Restore", $"Restored Power Plan -> {entry.OriginalSchemeGuid}");
        }
        else
        {
            _logger.Warning("Restore", $"Could not restore Power Plan {entry.OriginalSchemeGuid}");
        }
    }

    public static bool IsHibernationDisabled()
    {
        try
        {
            using var baseKey = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64);
            using var key = baseKey.OpenSubKey(@"SYSTEM\CurrentControlSet\Control\Power", writable: false);
            var val = key?.GetValue("HibernateEnabled");
            return val is int i && i == 0;
        }
        catch
        {
            return false;
        }
    }

    public async Task SetHibernationDisabledAsync(bool disable, CancellationToken cancellationToken = default)
    {
        var arg = disable ? "/h off" : "/h on";
        var res = await ProcessRunner.RunAsync("powercfg.exe", arg, cancellationToken: cancellationToken).ConfigureAwait(false);
        if (res.ExitCode == 0)
        {
            _logger.Success("Power", disable ? "Disabled Hibernation (hiberfil.sys removed)" : "Enabled Hibernation");
        }
        else
        {
            _logger.Warning("Power", $"powercfg {arg} failed: {res.StdErr.Trim()}");
        }
    }
}

using Optiwin.Core.Models;
using Optiwin.Core.Storage;

namespace Optiwin.Core.Engine;

public sealed class ScheduledTaskHelper
{
    private readonly AppLogger _logger;
    private Dictionary<string, bool> _taskEnabledCache = new(StringComparer.OrdinalIgnoreCase);

    public ScheduledTaskHelper(AppLogger logger)
    {
        _logger = logger;
    }

    public async Task RefreshCacheAsync(CancellationToken cancellationToken = default)
    {
        const string script =
            "Get-ScheduledTask | Where-Object { $_.TaskPath -like '\\Microsoft\\Windows\\*' } | " +
            "ForEach-Object { \"$($_.TaskPath)$($_.TaskName)|$($_.State)\" }";

        var result = await ProcessRunner.RunAsync(
            "powershell.exe",
            $"-NoProfile -NonInteractive -ExecutionPolicy Bypass -Command \"{script}\"",
            timeoutMs: 15000,
            cancellationToken: cancellationToken).ConfigureAwait(false);

        var updated = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);
        if (result.ExitCode == 0)
        {
            foreach (var rawLine in result.StdOut.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries))
            {
                var sep = rawLine.LastIndexOf('|');
                if (sep <= 0)
                {
                    continue;
                }

                var fullPath = rawLine[..sep].Trim();
                var state = rawLine[(sep + 1)..].Trim();
                updated[fullPath] = !string.Equals(state, "Disabled", StringComparison.OrdinalIgnoreCase);
            }
        }

        _taskEnabledCache = updated;
    }

    public bool IsActionApplied(ScheduledTaskAction action)
    {
        if (!_taskEnabledCache.TryGetValue(action.TaskPath, out var isEnabled))
        {
            // If task doesn't exist on this OS SKU, treat as already neutral/not needing action unless checked
            return true;
        }

        return action.DisableWhenEnabled ? !isEnabled : isEnabled;
    }

    public async Task ApplyAsync(
        ScheduledTaskAction action,
        bool enable,
        BackupSnapshot snapshot,
        CancellationToken cancellationToken = default)
    {
        if (!_taskEnabledCache.TryGetValue(action.TaskPath, out var wasEnabled))
        {
            _logger.Warning("Tasks", $"Scheduled task '{action.TaskPath}' not found; skipping.");
            return;
        }

        if (!snapshot.Entries.OfType<ScheduledTaskBackupEntry>().Any(e =>
                string.Equals(e.TaskPath, action.TaskPath, StringComparison.OrdinalIgnoreCase)))
        {
            snapshot.Entries.Add(new ScheduledTaskBackupEntry
            {
                TaskPath = action.TaskPath,
                WasEnabled = wasEnabled
            });
        }

        var shouldEnableTask = enable ? !action.DisableWhenEnabled : action.DisableWhenEnabled;
        var flag = shouldEnableTask ? "/ENABLE" : "/DISABLE";
        var res = await ProcessRunner.RunAsync(
            "schtasks.exe",
            $"/Change /TN \"{action.TaskPath}\" {flag}",
            cancellationToken: cancellationToken).ConfigureAwait(false);

        if (res.ExitCode == 0)
        {
            _taskEnabledCache[action.TaskPath] = shouldEnableTask;
            _logger.Success("Tasks", $"{(shouldEnableTask ? "Enabled" : "Disabled")} task {action.TaskPath}");
        }
        else
        {
            _logger.Warning("Tasks", $"Failed to change task '{action.TaskPath}': {res.StdErr.Trim()}");
        }
    }

    public async Task RestoreAsync(ScheduledTaskBackupEntry entry, CancellationToken cancellationToken = default)
    {
        var flag = entry.WasEnabled ? "/ENABLE" : "/DISABLE";
        var res = await ProcessRunner.RunAsync(
            "schtasks.exe",
            $"/Change /TN \"{entry.TaskPath}\" {flag}",
            cancellationToken: cancellationToken).ConfigureAwait(false);

        if (res.ExitCode == 0)
        {
            _taskEnabledCache[entry.TaskPath] = entry.WasEnabled;
            _logger.Success("Restore", $"Restored task {entry.TaskPath} -> {(entry.WasEnabled ? "Enabled" : "Disabled")}");
        }
        else
        {
            _logger.Warning("Restore", $"Could not restore task '{entry.TaskPath}': {res.StdErr.Trim()}");
        }
    }
}

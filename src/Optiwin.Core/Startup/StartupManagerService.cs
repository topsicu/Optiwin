using System.Diagnostics;
using Microsoft.Win32;
using Optiwin.Core.Detection;
using Optiwin.Core.Engine;
using Optiwin.Core.Models;
using Optiwin.Core.Storage;

namespace Optiwin.Core.Startup;

public sealed class StartupManagerService
{
    private readonly AppLogger _logger;
    private readonly RegistryHelper _registry;
    private readonly ScheduledTaskHelper _tasks;
    private readonly BackupStore _backupStore;
    private readonly SystemInfoService _systemInfo;

    public StartupManagerService(
        AppLogger logger,
        RegistryHelper registry,
        ScheduledTaskHelper tasks,
        BackupStore backupStore,
        SystemInfoService systemInfo)
    {
        _logger = logger;
        _registry = registry;
        _tasks = tasks;
        _backupStore = backupStore;
        _systemInfo = systemInfo;
    }

    public async Task<List<StartupEntry>> ScanAsync(CancellationToken cancellationToken = default)
    {
        var entries = new List<StartupEntry>();

        ScanRegistryKey(entries, RegistryHive.CurrentUser, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Run",
            StartupApprovedHelper.ApprovedRunSubKey, StartupSourceKind.RegistryCurrentUser, "HKCU Run");
        ScanRegistryKey(entries, RegistryHive.CurrentUser, @"SOFTWARE\Microsoft\Windows\CurrentVersion\RunOnce",
            StartupApprovedHelper.ApprovedRunSubKey, StartupSourceKind.RegistryCurrentUser, "HKCU RunOnce");

        ScanRegistryKey(entries, RegistryHive.LocalMachine, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Run",
            StartupApprovedHelper.ApprovedRunSubKey, StartupSourceKind.RegistryLocalMachine, "HKLM Run");
        ScanRegistryKey(entries, RegistryHive.LocalMachine, @"SOFTWARE\Microsoft\Windows\CurrentVersion\RunOnce",
            StartupApprovedHelper.ApprovedRunSubKey, StartupSourceKind.RegistryLocalMachine, "HKLM RunOnce");

        ScanRegistryKey(entries, RegistryHive.LocalMachine, @"SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Run",
            StartupApprovedHelper.ApprovedRun32SubKey, StartupSourceKind.RegistryWow6432, "HKLM Run (32-bit)");

        ScanStartupFolder(entries, Environment.GetFolderPath(Environment.SpecialFolder.Startup),
            RegistryHive.CurrentUser, StartupSourceKind.StartupFolderUser, "User Startup Folder");
        ScanStartupFolder(entries, Environment.GetFolderPath(Environment.SpecialFolder.CommonStartup),
            RegistryHive.LocalMachine, StartupSourceKind.StartupFolderCommon, "All Users Startup");

        await ScanLogonTasksAsync(entries, cancellationToken).ConfigureAwait(false);

        _logger.Info("Startup", $"Scanned {entries.Count} startup item(s).");
        return entries.OrderBy(e => e.Name, StringComparer.OrdinalIgnoreCase).ToList();
    }

    public async Task SetEnabledAsync(StartupEntry entry, bool enable, CancellationToken cancellationToken = default)
    {
        var sys = _systemInfo.GetSnapshot();
        var snapshot = new BackupSnapshot
        {
            OsEdition = sys.Edition,
            OsBuild = sys.BuildNumber,
            AppliedTweakNames = [$"{(enable ? "Enable" : "Disable")} Startup: {entry.Name}"]
        };

        if (entry.Source == StartupSourceKind.ScheduledTaskLogon && !string.IsNullOrWhiteSpace(entry.TaskPath))
        {
            await _tasks.ApplyAsync(
                new ScheduledTaskAction(entry.TaskPath, DisableWhenEnabled: true),
                enable: !enable,
                snapshot,
                cancellationToken).ConfigureAwait(false);
        }
        else if (!string.IsNullOrWhiteSpace(entry.ApprovedSubKey) && !string.IsNullOrWhiteSpace(entry.RegistryValueName))
        {
            var approvedAction = new RegistryAction(
                entry.Hive,
                entry.ApprovedSubKey,
                entry.RegistryValueName,
                StartupApprovedHelper.CreateApprovedBytes(enable),
                RegistryValueKind.Binary,
                StartupApprovedHelper.CreateApprovedBytes(!enable));

            _registry.Apply(approvedAction, enable: true, snapshot);
        }

        if (snapshot.Entries.Count > 0)
        {
            _backupStore.Save(snapshot);
        }

        entry.IsEnabled = enable;
        _logger.Success("Startup", $"{(enable ? "Enabled" : "Disabled")} startup item '{entry.Name}'.");
    }

    public async Task<bool> DeleteEntryAsync(StartupEntry entry, CancellationToken cancellationToken = default)
    {
        var sys = _systemInfo.GetSnapshot();
        var snapshot = new BackupSnapshot
        {
            OsEdition = sys.Edition,
            OsBuild = sys.BuildNumber,
            AppliedTweakNames = [$"Delete Startup: {entry.Name}"]
        };

        try
        {
            switch (entry.Source)
            {
                case StartupSourceKind.RegistryCurrentUser:
                case StartupSourceKind.RegistryLocalMachine:
                case StartupSourceKind.RegistryWow6432:
                    if (!string.IsNullOrWhiteSpace(entry.RegistrySubKey) && !string.IsNullOrWhiteSpace(entry.RegistryValueName))
                    {
                        _registry.Apply(
                            new RegistryAction(entry.Hive, entry.RegistrySubKey, entry.RegistryValueName, null, RegistryValueKind.String, DeleteOnEnable: true),
                            enable: true,
                            snapshot);

                        if (!string.IsNullOrWhiteSpace(entry.ApprovedSubKey))
                        {
                            using var baseKey = RegistryKey.OpenBaseKey(entry.Hive, RegistryView.Registry64);
                            using var appKey = baseKey.OpenSubKey(entry.ApprovedSubKey, writable: true);
                            appKey?.DeleteValue(entry.RegistryValueName, throwOnMissingValue: false);
                        }
                    }
                    break;

                case StartupSourceKind.StartupFolderUser:
                case StartupSourceKind.StartupFolderCommon:
                    if (!string.IsNullOrWhiteSpace(entry.FilePath) && File.Exists(entry.FilePath))
                    {
                        File.Delete(entry.FilePath);
                    }
                    break;

                case StartupSourceKind.ScheduledTaskLogon:
                    if (!string.IsNullOrWhiteSpace(entry.TaskPath))
                    {
                        var res = await ProcessRunner.RunAsync(
                            "schtasks.exe",
                            $"/Delete /TN \"{entry.TaskPath}\" /F",
                            cancellationToken: cancellationToken).ConfigureAwait(false);
                        if (res.ExitCode != 0)
                        {
                            _logger.Warning("Startup", $"Failed to delete scheduled task '{entry.TaskPath}': {res.StdErr.Trim()}");
                            return false;
                        }
                    }
                    break;
            }

            if (snapshot.Entries.Count > 0)
            {
                _backupStore.Save(snapshot);
            }

            _logger.Success("Startup", $"Deleted startup entry '{entry.Name}'.");
            return true;
        }
        catch (Exception ex)
        {
            _logger.Error("Startup", $"Error deleting startup entry '{entry.Name}': {ex.Message}");
            return false;
        }
    }

    public void OpenFileLocation(StartupEntry entry)
    {
        var target = !string.IsNullOrWhiteSpace(entry.FilePath) && File.Exists(entry.FilePath)
            ? entry.FilePath
            : entry.ExecutablePath;

        if (string.IsNullOrWhiteSpace(target))
        {
            _logger.Warning("Startup", $"No file path resolved for '{entry.Name}'.");
            return;
        }

        if (File.Exists(target))
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = "explorer.exe",
                Arguments = $"/select,\"{target}\"",
                UseShellExecute = true
            });
        }
        else
        {
            var dir = Path.GetDirectoryName(target);
            if (!string.IsNullOrWhiteSpace(dir) && Directory.Exists(dir))
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = "explorer.exe",
                    Arguments = $"\"{dir}\"",
                    UseShellExecute = true
                });
            }
            else
            {
                _logger.Warning("Startup", $"Path not found on disk: {target}");
            }
        }
    }

    private static void ScanRegistryKey(
        List<StartupEntry> entries,
        RegistryHive hive,
        string subKeyPath,
        string approvedSubKey,
        StartupSourceKind source,
        string sourceDisplay)
    {
        try
        {
            using var baseKey = RegistryKey.OpenBaseKey(hive, RegistryView.Registry64);
            using var key = baseKey.OpenSubKey(subKeyPath, writable: false);
            if (key is null) return;

            foreach (var valueName in key.GetValueNames())
            {
                if (string.IsNullOrWhiteSpace(valueName)) continue;
                var command = key.GetValue(valueName)?.ToString();
                if (string.IsNullOrWhiteSpace(command)) continue;

                var enabled = StartupApprovedHelper.ReadApprovalState(hive, approvedSubKey, valueName);
                entries.Add(new StartupEntry
                {
                    Id = $"reg:{hive}:{subKeyPath}:{valueName}",
                    Name = valueName,
                    Command = command,
                    ExecutablePath = StartupPathResolver.ExtractExecutablePath(command),
                    Source = source,
                    SourceDisplayName = sourceDisplay,
                    Hive = hive,
                    RegistrySubKey = subKeyPath,
                    RegistryValueName = valueName,
                    ApprovedSubKey = approvedSubKey,
                    IsEnabled = enabled
                });
            }
        }
        catch
        {
            // Ignore unreadable keys
        }
    }

    private static void ScanStartupFolder(
        List<StartupEntry> entries,
        string folderPath,
        RegistryHive hive,
        StartupSourceKind source,
        string sourceDisplay)
    {
        if (string.IsNullOrWhiteSpace(folderPath) || !Directory.Exists(folderPath))
        {
            return;
        }

        try
        {
            foreach (var file in Directory.EnumerateFiles(folderPath))
            {
                var fileName = Path.GetFileName(file);
                if (string.Equals(fileName, "desktop.ini", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                var enabled = StartupApprovedHelper.ReadApprovalState(
                    hive,
                    StartupApprovedHelper.ApprovedStartupFolderSubKey,
                    fileName);

                entries.Add(new StartupEntry
                {
                    Id = $"folder:{file}",
                    Name = Path.GetFileNameWithoutExtension(file),
                    Command = file,
                    ExecutablePath = file,
                    Source = source,
                    SourceDisplayName = sourceDisplay,
                    Hive = hive,
                    RegistryValueName = fileName,
                    ApprovedSubKey = StartupApprovedHelper.ApprovedStartupFolderSubKey,
                    FilePath = file,
                    IsEnabled = enabled
                });
            }
        }
        catch
        {
            // Ignore folder access failures
        }
    }

    private async Task ScanLogonTasksAsync(List<StartupEntry> entries, CancellationToken cancellationToken)
    {
        const string script =
            "Get-ScheduledTask | Where-Object { $_.TaskPath -notlike '\\Microsoft\\Windows\\*' -and ($_.Triggers | Where-Object { $_.CimClass.CimClassName -eq 'MSFT_TaskLogonTrigger' }) } | " +
            "ForEach-Object { $exec = ($_.Actions | Select-Object -First 1).Execute; \"$($_.TaskPath)$($_.TaskName)|$($_.TaskName)|$($_.State)|$exec\" }";

        var res = await ProcessRunner.RunAsync(
            "powershell.exe",
            $"-NoProfile -NonInteractive -ExecutionPolicy Bypass -Command \"{script}\"",
            timeoutMs: 15000,
            cancellationToken: cancellationToken).ConfigureAwait(false);

        if (res.ExitCode != 0 || string.IsNullOrWhiteSpace(res.StdOut))
        {
            return;
        }

        foreach (var rawLine in res.StdOut.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries))
        {
            var parts = rawLine.Split('|');
            if (parts.Length < 4) continue;

            var fullPath = parts[0].Trim();
            var taskName = parts[1].Trim();
            var state = parts[2].Trim();
            var exec = parts[3].Trim();

            if (string.IsNullOrWhiteSpace(fullPath) || string.IsNullOrWhiteSpace(taskName)) continue;

            entries.Add(new StartupEntry
            {
                Id = $"task:{fullPath}",
                Name = taskName,
                Command = string.IsNullOrWhiteSpace(exec) ? fullPath : exec,
                ExecutablePath = StartupPathResolver.ExtractExecutablePath(exec),
                Source = StartupSourceKind.ScheduledTaskLogon,
                SourceDisplayName = "Logon Task",
                TaskPath = fullPath,
                IsEnabled = !string.Equals(state, "Disabled", StringComparison.OrdinalIgnoreCase)
            });
        }
    }
}

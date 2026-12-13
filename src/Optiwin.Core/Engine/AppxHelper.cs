using Optiwin.Core.Models;
using Optiwin.Core.Storage;

namespace Optiwin.Core.Engine;

public sealed class AppxHelper
{
    private readonly AppLogger _logger;
    private HashSet<string> _installedPackages = new(StringComparer.OrdinalIgnoreCase);

    public AppxHelper(AppLogger logger)
    {
        _logger = logger;
    }

    public async Task RefreshCacheAsync(CancellationToken cancellationToken = default)
    {
        var result = await ProcessRunner.RunAsync(
            "powershell.exe",
            "-NoProfile -NonInteractive -ExecutionPolicy Bypass -Command \"Get-AppxPackage | Select-Object -ExpandProperty Name\"",
            timeoutMs: 20000,
            cancellationToken: cancellationToken).ConfigureAwait(false);

        var packages = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (result.ExitCode == 0)
        {
            foreach (var line in result.StdOut.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries))
            {
                packages.Add(line.Trim());
            }
        }

        _installedPackages = packages;
    }

    public bool IsRemoved(AppxRemovalAction action)
    {
        var pattern = action.PackagePattern.Trim('*');
        return !_installedPackages.Any(pkg => pkg.Contains(pattern, StringComparison.OrdinalIgnoreCase));
    }

    public bool IsOneDriveRemoved()
    {
        var userSetup = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            @"Microsoft\OneDrive\OneDrive.exe");
        var machineSetup = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
            @"Microsoft OneDrive\OneDrive.exe");
        var x86Setup = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),
            @"Microsoft OneDrive\OneDrive.exe");

        return !File.Exists(userSetup) && !File.Exists(machineSetup) && !File.Exists(x86Setup);
    }

    public async Task RemoveAppxAsync(AppxRemovalAction action, bool remove, CancellationToken cancellationToken = default)
    {
        if (!remove)
        {
            _logger.Info("Appx", $"'{action.DisplayPackageName}' cannot be reinstalled via toggle; use Microsoft Store if needed.");
            return;
        }

        var safePattern = action.PackagePattern.Replace("'", "''");
        var cmd =
            $"Get-AppxPackage -AllUsers '*{safePattern}*' | Remove-AppxPackage -AllUsers -ErrorAction SilentlyContinue; " +
            $"Get-AppxPackage '*{safePattern}*' | Remove-AppxPackage -ErrorAction SilentlyContinue; " +
            $"Get-AppxProvisionedPackage -Online | Where-Object {{ $_.DisplayName -like '*{safePattern}*' }} | Remove-AppxProvisionedPackage -Online -ErrorAction SilentlyContinue";

        var result = await ProcessRunner.RunAsync(
            "powershell.exe",
            $"-NoProfile -NonInteractive -ExecutionPolicy Bypass -Command \"{cmd}\"",
            timeoutMs: 30000,
            cancellationToken: cancellationToken).ConfigureAwait(false);

        if (result.ExitCode == 0)
        {
            _installedPackages.RemoveWhere(p => p.Contains(action.PackagePattern.Trim('*'), StringComparison.OrdinalIgnoreCase));
            _logger.Success("Appx", $"Removed Appx package(s) matching '{action.DisplayPackageName}'");
        }
        else
        {
            _logger.Warning("Appx", $"Appx removal for '{action.DisplayPackageName}' returned exit code {result.ExitCode}: {result.StdErr.Trim()}");
        }
    }

    public async Task UninstallOneDriveAsync(bool uninstall, CancellationToken cancellationToken = default)
    {
        if (!uninstall)
        {
            _logger.Info("OneDrive", "OneDrive cannot be restored automatically once uninstalled; download from Microsoft if needed.");
            return;
        }

        _logger.Info("OneDrive", "Stopping OneDrive process and running uninstaller...");
        await ProcessRunner.RunAsync("taskkill.exe", "/F /IM OneDrive.exe", cancellationToken: cancellationToken).ConfigureAwait(false);

        var sysRoot = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
        var setup64 = Path.Combine(sysRoot, @"SysWOW64\OneDriveSetup.exe");
        var setup32 = Path.Combine(sysRoot, @"System32\OneDriveSetup.exe");
        var setupExe = File.Exists(setup64) ? setup64 : File.Exists(setup32) ? setup32 : null;

        if (setupExe is null)
        {
            _logger.Warning("OneDrive", "OneDriveSetup.exe not found on this PC.");
            return;
        }

        var res = await ProcessRunner.RunAsync(setupExe, "/uninstall", timeoutMs: 45000, cancellationToken: cancellationToken).ConfigureAwait(false);
        if (res.ExitCode == 0)
        {
            _logger.Success("OneDrive", "Uninstalled Microsoft OneDrive.");
        }
        else
        {
            _logger.Warning("OneDrive", $"OneDrive uninstaller exited with code {res.ExitCode}.");
        }
    }
}

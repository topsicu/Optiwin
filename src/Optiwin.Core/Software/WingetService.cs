using Optiwin.Core.Engine;
using Optiwin.Core.Storage;

namespace Optiwin.Core.Software;

public sealed class WingetService
{
    private readonly AppLogger _logger;

    public WingetService(AppLogger logger)
    {
        _logger = logger;
    }

    public static string? ResolveWingetPath()
    {
        var localAppDataExe = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            @"Microsoft\WindowsApps\winget.exe");
        if (File.Exists(localAppDataExe))
        {
            return localAppDataExe;
        }

        var pathEnv = Environment.GetEnvironmentVariable("PATH") ?? string.Empty;
        foreach (var dir in pathEnv.Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries))
        {
            var candidate = Path.Combine(dir.Trim(), "winget.exe");
            if (File.Exists(candidate))
            {
                return candidate;
            }
        }

        try
        {
            var winApps = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
                "WindowsApps");
            if (Directory.Exists(winApps))
            {
                foreach (var dir in Directory.EnumerateDirectories(winApps, "Microsoft.DesktopAppInstaller_*"))
                {
                    var candidate = Path.Combine(dir, "winget.exe");
                    if (File.Exists(candidate))
                    {
                        return candidate;
                    }
                }
            }
        }
        catch
        {
            // ProgramFiles\WindowsApps may restrict enumeration
        }

        return null;
    }

    public bool IsWingetAvailable() => ResolveWingetPath() is not null;

    public async Task<IReadOnlyList<WingetPackageEntry>> ListInstalledAsync(CancellationToken cancellationToken = default)
    {
        var winget = ResolveWingetPath();
        if (winget is null)
        {
            _logger.Warning("Winget", "winget.exe was not found on this system.");
            return Array.Empty<WingetPackageEntry>();
        }

        var res = await ProcessRunner.RunAsync(
            winget,
            "list --disable-interactivity --accept-source-agreements",
            timeoutMs: 45000,
            cancellationToken: cancellationToken).ConfigureAwait(false);

        if (res.ExitCode != 0 && string.IsNullOrWhiteSpace(res.StdOut))
        {
            _logger.Warning("Winget", $"winget list exited with code {res.ExitCode}: {res.StdErr.Trim()}");
            return Array.Empty<WingetPackageEntry>();
        }

        return WingetOutputParser.ParseTable(res.StdOut);
    }

    public async Task<IReadOnlyList<WingetPackageEntry>> CheckUpgradesAsync(CancellationToken cancellationToken = default)
    {
        var winget = ResolveWingetPath();
        if (winget is null)
        {
            _logger.Warning("Winget", "winget.exe was not found on this system.");
            return Array.Empty<WingetPackageEntry>();
        }

        var res = await ProcessRunner.RunAsync(
            winget,
            "upgrade --disable-interactivity --accept-source-agreements",
            timeoutMs: 60000,
            cancellationToken: cancellationToken).ConfigureAwait(false);

        var parsed = WingetOutputParser.ParseTable(res.StdOut)
            .Where(e => !string.IsNullOrWhiteSpace(e.AvailableVersion) &&
                        !string.Equals(e.AvailableVersion, "Unknown", StringComparison.OrdinalIgnoreCase))
            .ToList();

        _logger.Info("Winget", $"Checked updates: {parsed.Count} upgradable package(s) found.");
        return parsed;
    }

    public async Task<IReadOnlyList<WingetPackageEntry>> SearchAsync(
        string query,
        CancellationToken cancellationToken = default)
    {
        var winget = ResolveWingetPath();
        if (winget is null || string.IsNullOrWhiteSpace(query))
        {
            return Array.Empty<WingetPackageEntry>();
        }

        var sanitized = query.Replace("\"", string.Empty).Trim();
        var res = await ProcessRunner.RunAsync(
            winget,
            $"search \"{sanitized}\" --count 25 --disable-interactivity --accept-source-agreements",
            timeoutMs: 45000,
            cancellationToken: cancellationToken).ConfigureAwait(false);

        return WingetOutputParser.ParseTable(res.StdOut);
    }

    public async Task<WingetBatchResult> InstallBatchAsync(
        IReadOnlyList<(string Id, string Name)> packages,
        IProgress<(int Current, int Total, string Label)>? progress = null,
        CancellationToken cancellationToken = default)
    {
        return await ExecuteBatchAsync("install", packages, progress, cancellationToken).ConfigureAwait(false);
    }

    public async Task<WingetBatchResult> UpgradeBatchAsync(
        IReadOnlyList<(string Id, string Name)> packages,
        IProgress<(int Current, int Total, string Label)>? progress = null,
        CancellationToken cancellationToken = default)
    {
        return await ExecuteBatchAsync("upgrade", packages, progress, cancellationToken).ConfigureAwait(false);
    }

    public async Task<bool> UninstallAsync(
        string wingetId,
        string displayName,
        CancellationToken cancellationToken = default)
    {
        var winget = ResolveWingetPath();
        if (winget is null) return false;

        _logger.Info("Winget", $"Uninstalling {displayName} ({wingetId})...");
        var res = await ProcessRunner.RunAsync(
            winget,
            $"uninstall --id \"{wingetId}\" --exact --silent --disable-interactivity",
            timeoutMs: 180000,
            cancellationToken: cancellationToken).ConfigureAwait(false);

        if (res.ExitCode == 0)
        {
            _logger.Success("Winget", $"Uninstalled {displayName}.");
            return true;
        }

        _logger.Warning("Winget", $"Uninstall '{displayName}' exited with code {res.ExitCode}.");
        return false;
    }

    private async Task<WingetBatchResult> ExecuteBatchAsync(
        string verb,
        IReadOnlyList<(string Id, string Name)> packages,
        IProgress<(int Current, int Total, string Label)>? progress,
        CancellationToken cancellationToken)
    {
        var winget = ResolveWingetPath();
        if (winget is null)
        {
            _logger.Error("Winget", "Cannot run batch operation: winget.exe not found.");
            return new WingetBatchResult(0, packages.Count, packages.Select(p => p.Id).ToList());
        }

        var succeeded = 0;
        var failed = new List<string>();

        for (var i = 0; i < packages.Count; i++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var (id, name) = packages[i];
            progress?.Report((i + 1, packages.Count, $"{(verb == "upgrade" ? "Updating" : "Installing")} {name}..."));
            _logger.Info("Winget", $"[{i + 1}/{packages.Count}] {verb} {name} ({id})...");

            var res = await ProcessRunner.RunAsync(
                winget,
                $"{verb} --id \"{id}\" --exact --silent --accept-package-agreements --accept-source-agreements --disable-interactivity",
                timeoutMs: 300000,
                cancellationToken: cancellationToken).ConfigureAwait(false);

            if (res.ExitCode == 0)
            {
                succeeded++;
                _logger.Success("Winget", $"{name} completed.");
            }
            else
            {
                failed.Add(id);
                _logger.Warning("Winget", $"{name} ({id}) exited with code {res.ExitCode}.");
            }
        }

        return new WingetBatchResult(succeeded, failed.Count, failed);
    }
}

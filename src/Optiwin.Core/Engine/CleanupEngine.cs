using System.Runtime.InteropServices;
using System.ServiceProcess;
using Optiwin.Core.Models;
using Optiwin.Core.Storage;

namespace Optiwin.Core.Engine;

public sealed class CleanupEngine
{
    private const uint SherbNoConfirmation = 0x00000001;
    private const uint SherbNoProgressUi = 0x00000002;
    private const uint SherbNoSound = 0x00000004;

    private readonly AppLogger _logger;

    [StructLayout(LayoutKind.Sequential, Pack = 8)]
    private struct ShQueryRbInfo
    {
        public int cbSize;
        public long i64Size;
        public long i64NumItems;
    }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    private static extern int SHQueryRecycleBinW(string? pszRootPath, ref ShQueryRbInfo pSHQueryRBInfo);

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    private static extern int SHEmptyRecycleBinW(IntPtr hwnd, string? pszRootPath, uint dwFlags);

    public CleanupEngine(AppLogger logger)
    {
        _logger = logger;
    }

    public Task<List<CleanupScanResult>> ScanAsync(
        IEnumerable<CleanupTarget> targets,
        CancellationToken cancellationToken = default)
    {
        return Task.Run(() =>
        {
            var results = new List<CleanupScanResult>();
            foreach (var target in targets)
            {
                cancellationToken.ThrowIfCancellationRequested();

                long totalBytes = 0;
                int totalFiles = 0;

                if (target.Kind == CleanupKind.RecycleBin)
                {
                    var info = new ShQueryRbInfo { cbSize = Marshal.SizeOf<ShQueryRbInfo>() };
                    if (SHQueryRecycleBinW(null, ref info) == 0)
                    {
                        totalBytes = Math.Max(0, info.i64Size);
                        totalFiles = (int)Math.Min(int.MaxValue, Math.Max(0, info.i64NumItems));
                    }
                }
                else
                {
                    foreach (var rawPath in target.Paths)
                    {
                        var expanded = Environment.ExpandEnvironmentVariables(rawPath);
                        if (!Directory.Exists(expanded))
                        {
                            continue;
                        }

                        var (bytes, count) = ScanDirectory(expanded, target.FilePattern ?? "*", cancellationToken);
                        totalBytes += bytes;
                        totalFiles += count;
                    }
                }

                results.Add(new CleanupScanResult
                {
                    Target = target,
                    Bytes = totalBytes,
                    FileCount = totalFiles,
                    IsSelected = target.DefaultSelected
                });
            }

            return results;
        }, cancellationToken);
    }

    public Task<List<CleanupRunResult>> CleanAsync(
        IEnumerable<CleanupTarget> selectedTargets,
        CancellationToken cancellationToken = default)
    {
        return Task.Run(() =>
        {
            var results = new List<CleanupRunResult>();

            foreach (var target in selectedTargets)
            {
                cancellationToken.ThrowIfCancellationRequested();

                if (target.Kind == CleanupKind.RecycleBin)
                {
                    var info = new ShQueryRbInfo { cbSize = Marshal.SizeOf<ShQueryRbInfo>() };
                    _ = SHQueryRecycleBinW(null, ref info);
                    var hr = SHEmptyRecycleBinW(IntPtr.Zero, null, SherbNoConfirmation | SherbNoProgressUi | SherbNoSound);
                    var freed = hr == 0 ? Math.Max(0, info.i64Size) : 0;
                    var count = hr == 0 ? (int)Math.Min(int.MaxValue, Math.Max(0, info.i64NumItems)) : 0;
                    _logger.Success("Cleanup", $"Emptied Recycle Bin ({FormatBytes(freed)})");
                    results.Add(new CleanupRunResult(target.Id, target.Name, freed, count, 0));
                    continue;
                }

                var shouldRestartWu = false;
                if (target.Kind == CleanupKind.WindowsUpdateDownloadCache)
                {
                    shouldRestartWu = TryStopServiceForCleanup("wuauserv");
                }

                long freedBytes = 0;
                int deletedFiles = 0;
                int skippedLocked = 0;

                try
                {
                    foreach (var rawPath in target.Paths)
                    {
                        var expanded = Environment.ExpandEnvironmentVariables(rawPath);
                        if (!Directory.Exists(expanded))
                        {
                            continue;
                        }

                        var (fBytes, fDeleted, fSkipped) = CleanDirectoryContents(
                            expanded,
                            target.FilePattern ?? "*",
                            deleteEmptySubdirs: string.IsNullOrWhiteSpace(target.FilePattern) || target.FilePattern == "*",
                            cancellationToken);

                        freedBytes += fBytes;
                        deletedFiles += fDeleted;
                        skippedLocked += fSkipped;
                    }
                }
                finally
                {
                    if (shouldRestartWu)
                    {
                        TryStartServiceAfterCleanup("wuauserv");
                    }
                }

                _logger.Success(
                    "Cleanup",
                    $"{target.Name}: freed {FormatBytes(freedBytes)} ({deletedFiles} files deleted, {skippedLocked} in-use skipped)");
                results.Add(new CleanupRunResult(target.Id, target.Name, freedBytes, deletedFiles, skippedLocked));
            }

            return results;
        }, cancellationToken);
    }

    public static string FormatBytes(long bytes)
    {
        if (bytes < 1024) return $"{bytes} B";
        if (bytes < 1024 * 1024) return $"{bytes / 1024.0:F1} KB";
        if (bytes < 1024L * 1024 * 1024) return $"{bytes / (1024.0 * 1024.0):F1} MB";
        return $"{bytes / (1024.0 * 1024.0 * 1024.0):F2} GB";
    }

    private static (long Bytes, int Count) ScanDirectory(string rootDir, string pattern, CancellationToken ct)
    {
        long bytes = 0;
        int count = 0;

        try
        {
            var opts = new EnumerationOptions
            {
                IgnoreInaccessible = true,
                RecurseSubdirectories = true,
                AttributesToSkip = FileAttributes.ReparsePoint
            };

            foreach (var file in Directory.EnumerateFiles(rootDir, pattern, opts))
            {
                ct.ThrowIfCancellationRequested();
                try
                {
                    var fi = new FileInfo(file);
                    bytes += fi.Length;
                    count++;
                }
                catch
                {
                    // Skip inaccessible file metadata
                }
            }
        }
        catch
        {
            // Skip inaccessible root
        }

        return (bytes, count);
    }

    private static (long FreedBytes, int DeletedFiles, int SkippedLocked) CleanDirectoryContents(
        string rootDir,
        string pattern,
        bool deleteEmptySubdirs,
        CancellationToken ct)
    {
        long freedBytes = 0;
        int deleted = 0;
        int skipped = 0;

        try
        {
            var opts = new EnumerationOptions
            {
                IgnoreInaccessible = true,
                RecurseSubdirectories = true,
                AttributesToSkip = FileAttributes.ReparsePoint
            };

            foreach (var file in Directory.EnumerateFiles(rootDir, pattern, opts))
            {
                ct.ThrowIfCancellationRequested();
                try
                {
                    var fi = new FileInfo(file);
                    if (fi.IsReadOnly)
                    {
                        fi.IsReadOnly = false;
                    }

                    var len = fi.Length;
                    fi.Delete();
                    freedBytes += len;
                    deleted++;
                }
                catch (OperationCanceledException)
                {
                    throw;
                }
                catch
                {
                    skipped++;
                }
            }

            if (deleteEmptySubdirs)
            {
                foreach (var dir in Directory.EnumerateDirectories(rootDir, "*", opts).OrderByDescending(d => d.Length))
                {
                    try
                    {
                        if (!Directory.EnumerateFileSystemEntries(dir).Any())
                        {
                            Directory.Delete(dir, recursive: false);
                        }
                    }
                    catch
                    {
                        // Ignore locked directories
                    }
                }
            }
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch
        {
            // Ignore top-level enumeration failure
        }

        return (freedBytes, deleted, skipped);
    }

    private bool TryStopServiceForCleanup(string serviceName)
    {
        try
        {
            using var sc = new ServiceController(serviceName);
            if (sc.Status == ServiceControllerStatus.Running && sc.CanStop)
            {
                sc.Stop();
                sc.WaitForStatus(ServiceControllerStatus.Stopped, TimeSpan.FromSeconds(10));
                _logger.Info("Cleanup", $"Temporarily stopped '{serviceName}' to clear update cache.");
                return true;
            }
        }
        catch (Exception ex)
        {
            _logger.Warning("Cleanup", $"Could not stop '{serviceName}': {ex.Message}");
        }
        return false;
    }

    private void TryStartServiceAfterCleanup(string serviceName)
    {
        try
        {
            using var sc = new ServiceController(serviceName);
            if (sc.Status == ServiceControllerStatus.Stopped)
            {
                sc.Start();
                sc.WaitForStatus(ServiceControllerStatus.Running, TimeSpan.FromSeconds(10));
            }
        }
        catch (Exception ex)
        {
            _logger.Warning("Cleanup", $"Could not restart '{serviceName}': {ex.Message}");
        }
    }
}

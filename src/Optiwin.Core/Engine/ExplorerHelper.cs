using System.Diagnostics;
using Optiwin.Core.Storage;

namespace Optiwin.Core.Engine;

public sealed class ExplorerHelper
{
    private readonly AppLogger _logger;

    public ExplorerHelper(AppLogger logger)
    {
        _logger = logger;
    }

    public Task RestartExplorerAsync()
    {
        return Task.Run(() =>
        {
            try
            {
                foreach (var proc in Process.GetProcessesByName("explorer"))
                {
                    try
                    {
                        proc.Kill(entireProcessTree: false);
                        proc.WaitForExit(3000);
                    }
                    catch
                    {
                        // Ignore individual explorer process kill errors
                    }
                    finally
                    {
                        proc.Dispose();
                    }
                }

                Thread.Sleep(400);
                Process.Start(new ProcessStartInfo
                {
                    FileName = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "explorer.exe"),
                    UseShellExecute = true
                });

                _logger.Success("Explorer", "Restarted explorer.exe cleanly.");
            }
            catch (Exception ex)
            {
                _logger.Error("Explorer", $"Failed to restart Explorer: {ex.Message}");
            }
        });
    }
}

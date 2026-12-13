using Optiwin.Core.Models;

namespace Optiwin.Core.Storage;

public sealed class AppLogger
{
    private readonly AppDataPaths _paths;
    private readonly object _sync = new();
    private readonly List<LogEntry> _entries = new();

    public event Action<LogEntry>? EntryLogged;

    public AppLogger(AppDataPaths paths)
    {
        _paths = paths;
    }

    public IReadOnlyList<LogEntry> GetEntries()
    {
        lock (_sync)
        {
            return _entries.ToList();
        }
    }

    public void Clear()
    {
        lock (_sync)
        {
            _entries.Clear();
        }
    }

    public void Info(string source, string message) => Log(LogSeverity.Info, source, message);
    public void Success(string source, string message) => Log(LogSeverity.Success, source, message);
    public void Warning(string source, string message) => Log(LogSeverity.Warning, source, message);
    public void Error(string source, string message) => Log(LogSeverity.Error, source, message);

    public void Log(LogSeverity severity, string source, string message)
    {
        var entry = new LogEntry(DateTime.Now, severity, source, message);

        lock (_sync)
        {
            _entries.Add(entry);
            try
            {
                var logFile = Path.Combine(_paths.LogsDirectory, $"optiwin_{DateTime.Now:yyyyMMdd}.log");
                File.AppendAllText(logFile, entry.FormattedLine + Environment.NewLine);
            }
            catch
            {
                // Logging should never crash optimization execution
            }
        }

        EntryLogged?.Invoke(entry);
    }
}

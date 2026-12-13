using System.Text.Json;
using System.Text.Json.Serialization;
using Optiwin.Core.Models;

namespace Optiwin.Core.Storage;

public sealed class BackupStore
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly AppDataPaths _paths;

    public BackupStore(AppDataPaths paths)
    {
        _paths = paths;
    }

    public string Save(BackupSnapshot snapshot)
    {
        Directory.CreateDirectory(_paths.BackupsDirectory);
        var stamp = snapshot.CreatedUtc.ToLocalTime().ToString("yyyyMMdd_HHmmss");
        var fileName = $"backup_{stamp}_{snapshot.Id}.json";
        var fullPath = Path.Combine(_paths.BackupsDirectory, fileName);
        var json = JsonSerializer.Serialize(snapshot, JsonOptions);
        File.WriteAllText(fullPath, json);
        return fullPath;
    }

    public IReadOnlyList<BackupSnapshot> ListSnapshots()
    {
        if (!Directory.Exists(_paths.BackupsDirectory))
        {
            return Array.Empty<BackupSnapshot>();
        }

        var result = new List<BackupSnapshot>();
        foreach (var file in Directory.EnumerateFiles(_paths.BackupsDirectory, "*.json"))
        {
            try
            {
                var json = File.ReadAllText(file);
                var snapshot = JsonSerializer.Deserialize<BackupSnapshot>(json, JsonOptions);
                if (snapshot is not null)
                {
                    result.Add(snapshot);
                }
            }
            catch
            {
                // Ignore corrupted backup files
            }
        }

        return result.OrderByDescending(s => s.CreatedUtc).ToList();
    }

    public BackupSnapshot? LoadById(string snapshotId)
    {
        return ListSnapshots().FirstOrDefault(s => string.Equals(s.Id, snapshotId, StringComparison.OrdinalIgnoreCase));
    }

    public bool DeleteById(string snapshotId)
    {
        if (!Directory.Exists(_paths.BackupsDirectory))
        {
            return false;
        }

        foreach (var file in Directory.EnumerateFiles(_paths.BackupsDirectory, "*.json"))
        {
            try
            {
                var json = File.ReadAllText(file);
                var snapshot = JsonSerializer.Deserialize<BackupSnapshot>(json, JsonOptions);
                if (snapshot is not null && string.Equals(snapshot.Id, snapshotId, StringComparison.OrdinalIgnoreCase))
                {
                    File.Delete(file);
                    return true;
                }
            }
            catch
            {
                // Continue scanning
            }
        }

        return false;
    }
}

using System.Text.Json;
using System.Text.Json.Serialization;
using Optiwin.Core.Models;

namespace Optiwin.Core.Storage;

public sealed class ProfileStore
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly AppDataPaths _paths;

    public ProfileStore(AppDataPaths paths)
    {
        _paths = paths;
    }

    public void Export(PresetProfile profile, string filePath)
    {
        var dir = Path.GetDirectoryName(filePath);
        if (!string.IsNullOrWhiteSpace(dir))
        {
            Directory.CreateDirectory(dir);
        }

        var json = JsonSerializer.Serialize(profile, JsonOptions);
        File.WriteAllText(filePath, json);
    }

    public PresetProfile Import(string filePath)
    {
        var json = File.ReadAllText(filePath);
        return JsonSerializer.Deserialize<PresetProfile>(json, JsonOptions)
               ?? throw new InvalidDataException("Profile JSON was empty or invalid.");
    }

    public string GetDefaultProfilesDirectory()
    {
        Directory.CreateDirectory(_paths.ProfilesDirectory);
        return _paths.ProfilesDirectory;
    }
}

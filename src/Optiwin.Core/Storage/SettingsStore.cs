using System.Text.Json;

namespace Optiwin.Core.Storage;

public sealed class AppSettings
{
    public bool IsDarkTheme { get; set; } = true;
    public bool DefaultCreateRestorePoint { get; set; } = false;
    public string AccentColorKey { get; set; } = "Blue";
    public string GlassPreset { get; set; } = "Smoked";
    public double GlassBlurAmount { get; set; } = 0.42;
    public double GlassRefraction { get; set; } = 0.69;
    public double GlassDarkness { get; set; } = 0.30;
    public double GlassChromAberration { get; set; } = 0.05;
}

public sealed class SettingsStore
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true
    };

    private readonly AppDataPaths _paths;

    public SettingsStore(AppDataPaths paths)
    {
        _paths = paths;
    }

    public AppSettings Load()
    {
        if (!File.Exists(_paths.SettingsFilePath))
        {
            return new AppSettings();
        }

        try
        {
            var json = File.ReadAllText(_paths.SettingsFilePath);
            return JsonSerializer.Deserialize<AppSettings>(json, JsonOptions) ?? new AppSettings();
        }
        catch
        {
            return new AppSettings();
        }
    }

    public void Save(AppSettings settings)
    {
        Directory.CreateDirectory(_paths.RootDirectory);
        var json = JsonSerializer.Serialize(settings, JsonOptions);
        File.WriteAllText(_paths.SettingsFilePath, json);
    }
}

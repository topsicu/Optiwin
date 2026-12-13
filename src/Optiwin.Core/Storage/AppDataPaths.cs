namespace Optiwin.Core.Storage;

public sealed class AppDataPaths
{
    public string RootDirectory { get; }
    public string SettingsFilePath => Path.Combine(RootDirectory, "settings.json");
    public string BackupsDirectory => Path.Combine(RootDirectory, "backups");
    public string ProfilesDirectory => Path.Combine(RootDirectory, "profiles");
    public string LogsDirectory => Path.Combine(RootDirectory, "logs");

    public AppDataPaths(string? customRoot = null)
    {
        RootDirectory = string.IsNullOrWhiteSpace(customRoot)
            ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Optiwin")
            : customRoot;

        Directory.CreateDirectory(RootDirectory);
        Directory.CreateDirectory(BackupsDirectory);
        Directory.CreateDirectory(ProfilesDirectory);
        Directory.CreateDirectory(LogsDirectory);
    }
}

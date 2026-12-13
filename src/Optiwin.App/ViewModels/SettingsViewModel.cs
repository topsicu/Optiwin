using System.Diagnostics;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Optiwin.Core.Models;
using Optiwin.Core.Storage;
using Wpf.Ui.Appearance;

namespace Optiwin.App.ViewModels;

public sealed partial class SettingsViewModel : ObservableObject
{
    private readonly SettingsStore _settingsStore;
    private readonly AppDataPaths _paths;

    public SystemSnapshotInfo SystemInfo { get; }
    public string DataDirectoryPath => _paths.RootDirectory;

    [ObservableProperty]
    private bool _isDarkTheme;

    [ObservableProperty]
    private bool _defaultCreateRestorePoint;

    public SettingsViewModel(
        SettingsStore settingsStore,
        AppDataPaths paths,
        SystemSnapshotInfo systemInfo)
    {
        _settingsStore = settingsStore;
        _paths = paths;
        SystemInfo = systemInfo;

        var current = _settingsStore.Load();
        _isDarkTheme = current.IsDarkTheme;
        _defaultCreateRestorePoint = current.DefaultCreateRestorePoint;
    }

    partial void OnIsDarkThemeChanged(bool value)
    {
        ApplicationThemeManager.Apply(value ? ApplicationTheme.Dark : ApplicationTheme.Light);
        Save();
    }

    partial void OnDefaultCreateRestorePointChanged(bool value) => Save();

    [RelayCommand]
    private void OpenDataFolder()
    {
        Process.Start(new ProcessStartInfo
        {
            FileName = "explorer.exe",
            Arguments = $"\"{_paths.RootDirectory}\"",
            UseShellExecute = true
        });
    }

    private void Save()
    {
        _settingsStore.Save(new AppSettings
        {
            IsDarkTheme = IsDarkTheme,
            DefaultCreateRestorePoint = DefaultCreateRestorePoint
        });
    }
}

using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Windows.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Optiwin.App.Resources;
using Optiwin.Core.Models;
using Optiwin.Core.Storage;

namespace Optiwin.App.ViewModels;

public sealed partial class AccentChoiceViewModel : ObservableObject
{
    public string Key { get; }
    public string DisplayName { get; }
    public Brush SwatchBrush { get; }

    [ObservableProperty]
    private bool _isSelected;

    public AccentChoiceViewModel(AccentOption option, bool isSelected)
    {
        Key = option.Key;
        DisplayName = option.DisplayName;
        SwatchBrush = new SolidColorBrush(option.PrimaryColor);
        _isSelected = isSelected;
    }
}

public sealed partial class SettingsViewModel : ObservableObject
{
    private readonly SettingsStore _settingsStore;
    private readonly AppDataPaths _paths;
    private bool _suppressPresetOverride;

    public SystemSnapshotInfo SystemInfo { get; }
    public string DataDirectoryPath => _paths.RootDirectory;

    public ObservableCollection<AccentChoiceViewModel> AccentChoices { get; } = new();

    [ObservableProperty]
    private bool _isDarkTheme;

    [ObservableProperty]
    private bool _defaultCreateRestorePoint;

    [ObservableProperty]
    private string _selectedAccentKey = "Blue";

    [ObservableProperty]
    private string _selectedGlassPreset = "Smoked";

    [ObservableProperty]
    private double _glassBlurAmount;

    [ObservableProperty]
    private double _glassRefraction;

    [ObservableProperty]
    private double _glassDarkness;

    [ObservableProperty]
    private double _glassChromAberration;

    public bool IsClearPreset => string.Equals(SelectedGlassPreset, "Clear", StringComparison.OrdinalIgnoreCase);
    public bool IsFrostedPreset => string.Equals(SelectedGlassPreset, "Frosted", StringComparison.OrdinalIgnoreCase);
    public bool IsSmokedPreset => string.Equals(SelectedGlassPreset, "Smoked", StringComparison.OrdinalIgnoreCase);

    public SettingsViewModel(
        SettingsStore settingsStore,
        AppDataPaths paths,
        SystemSnapshotInfo systemInfo)
    {
        _settingsStore = settingsStore;
        _paths = paths;
        SystemInfo = systemInfo;

        var current = _settingsStore.Load();
        _suppressPresetOverride = true;
        _isDarkTheme = current.IsDarkTheme;
        _defaultCreateRestorePoint = current.DefaultCreateRestorePoint;
        _selectedAccentKey = current.AccentColorKey;
        _selectedGlassPreset = current.GlassPreset;
        _glassBlurAmount = current.GlassBlurAmount;
        _glassRefraction = current.GlassRefraction;
        _glassDarkness = current.GlassDarkness;
        _glassChromAberration = current.GlassChromAberration;
        _suppressPresetOverride = false;

        foreach (var opt in ThemeManager.AccentOptions)
        {
            AccentChoices.Add(new AccentChoiceViewModel(opt, string.Equals(opt.Key, _selectedAccentKey, StringComparison.OrdinalIgnoreCase)));
        }
    }

    partial void OnIsDarkThemeChanged(bool value)
    {
        ThemeManager.ApplyTheme(value);
        Save();
    }

    partial void OnDefaultCreateRestorePointChanged(bool value) => Save();

    partial void OnSelectedGlassPresetChanged(string value)
    {
        OnPropertyChanged(nameof(IsClearPreset));
        OnPropertyChanged(nameof(IsFrostedPreset));
        OnPropertyChanged(nameof(IsSmokedPreset));
    }

    partial void OnGlassBlurAmountChanged(double value) => OnGlassSliderUpdated();
    partial void OnGlassRefractionChanged(double value) => OnGlassSliderUpdated();
    partial void OnGlassDarknessChanged(double value) => OnGlassSliderUpdated();
    partial void OnGlassChromAberrationChanged(double value) => OnGlassSliderUpdated();

    [RelayCommand]
    private void SelectAccent(AccentChoiceViewModel? choice)
    {
        if (choice is null) return;
        SelectedAccentKey = choice.Key;
        foreach (var item in AccentChoices)
        {
            item.IsSelected = ReferenceEquals(item, choice);
        }

        ThemeManager.ApplyAccent(choice.Key);
        Save();
    }

    [RelayCommand]
    private void ApplyGlassPreset(string? presetName)
    {
        if (string.IsNullOrWhiteSpace(presetName)) return;

        var opts = GlassAppearanceOptions.FromPreset(presetName);
        _suppressPresetOverride = true;
        try
        {
            GlassBlurAmount = opts.BlurAmount;
            GlassRefraction = opts.Refraction;
            GlassDarkness = opts.Darkness;
            GlassChromAberration = opts.ChromAberration;
            SelectedGlassPreset = presetName;
        }
        finally
        {
            _suppressPresetOverride = false;
        }

        ThemeManager.ApplyGlass(opts);
        Save();
    }

    [RelayCommand]
    private void ResetAppearanceDefaults()
    {
        var smoked = GlassAppearanceOptions.Smoked;
        _suppressPresetOverride = true;
        try
        {
            GlassBlurAmount = smoked.BlurAmount;
            GlassRefraction = smoked.Refraction;
            GlassDarkness = smoked.Darkness;
            GlassChromAberration = smoked.ChromAberration;
            SelectedGlassPreset = "Smoked";
        }
        finally
        {
            _suppressPresetOverride = false;
        }

        var blueChoice = AccentChoices.FirstOrDefault(a => a.Key == "Blue");
        if (blueChoice is not null)
        {
            SelectAccent(blueChoice);
        }

        ThemeManager.ApplyGlass(smoked);
        Save();
    }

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

    private void OnGlassSliderUpdated()
    {
        if (_suppressPresetOverride) return;

        SelectedGlassPreset = "Custom";
        ThemeManager.ApplyGlass(new GlassAppearanceOptions(
            GlassBlurAmount,
            GlassRefraction,
            GlassDarkness,
            GlassChromAberration));
        Save();
    }

    private void Save()
    {
        _settingsStore.Save(new AppSettings
        {
            IsDarkTheme = IsDarkTheme,
            DefaultCreateRestorePoint = DefaultCreateRestorePoint,
            AccentColorKey = SelectedAccentKey,
            GlassPreset = SelectedGlassPreset,
            GlassBlurAmount = GlassBlurAmount,
            GlassRefraction = GlassRefraction,
            GlassDarkness = GlassDarkness,
            GlassChromAberration = GlassChromAberration
        });
    }
}

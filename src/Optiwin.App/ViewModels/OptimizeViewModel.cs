using System.Collections.ObjectModel;
using System.IO;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Win32;
using Optiwin.Core.Editions;
using Optiwin.Core.Engine;
using Optiwin.Core.Models;
using Optiwin.Core.Storage;

namespace Optiwin.App.ViewModels;

public sealed partial class CategoryPillViewModel : ObservableObject
{
    public TweakCategory Category { get; }
    public string Title { get; }

    [ObservableProperty]
    private int _totalCount;

    [ObservableProperty]
    private int _pendingCount;

    [ObservableProperty]
    private bool _isSelected;

    public CategoryPillViewModel(TweakCategory category, string title)
    {
        Category = category;
        Title = title;
    }
}

public sealed record PreApplyItemViewModel(
    string Title,
    string ActionBadge,
    string BadgeHex,
    string? WarningLabel,
    bool IsWarning);

public sealed partial class OptimizeViewModel : ObservableObject
{
    private readonly IWindowsEditionModule _editionModule;
    private readonly OptimizationEngine _engine;
    private readonly CleanupEngine _cleanupEngine;
    private readonly ProfileStore _profileStore;
    private readonly SettingsStore _settingsStore;
    private readonly AppLogger _logger;
    private readonly Action<RestartRequirement> _onRestartNeeded;
    private readonly Action<int> _onPendingCountChanged;

    private readonly List<TweakItemViewModel> _allTweaks = new();

    public event Action? CategoryChanged;

    public ObservableCollection<CategoryPillViewModel> Categories { get; } = new();
    public ObservableCollection<TweakItemViewModel> FilteredTweaks { get; } = new();
    public ObservableCollection<CleanupItemViewModel> CleanupItems { get; } = new();
    public ObservableCollection<PresetProfile> BuiltInPresets { get; } = new();
    public ObservableCollection<TweakDefinition> ScoreRecommendations { get; } = new();
    public ObservableCollection<PreApplyItemViewModel> PreApplyItems { get; } = new();

    public IReadOnlyList<string> RiskFilterOptions { get; } = ["All Risks", "Safe", "Moderate", "Advanced"];
    public IReadOnlyList<string> StateFilterOptions { get; } = ["All States", "Enabled", "Disabled", "Pending Changes"];

    [ObservableProperty]
    private CategoryPillViewModel? _selectedCategory;

    [ObservableProperty]
    private string _searchText = string.Empty;

    [ObservableProperty]
    private string _selectedRiskFilter = "All Risks";

    [ObservableProperty]
    private string _selectedStateFilter = "All States";

    [ObservableProperty]
    private bool _createRestorePoint;

    [ObservableProperty]
    private bool _isBusy;

    [ObservableProperty]
    private string _busyMessage = string.Empty;

    [ObservableProperty]
    private int _progressValue;

    [ObservableProperty]
    private int _progressMax = 1;

    [ObservableProperty]
    private int _pendingTweakCount;

    [ObservableProperty]
    private int _selectedCleanupCount;

    [ObservableProperty]
    private long _totalReclaimableBytes;

    [ObservableProperty]
    private int _tweakGridColumns = 2;

    [ObservableProperty]
    private int _scorePercent = 100;

    [ObservableProperty]
    private string _scoreBadgeText = "Scanning...";

    [ObservableProperty]
    private string _scoreSummaryText = string.Empty;

    [ObservableProperty]
    private bool _isScorePanelOpen;

    [ObservableProperty]
    private bool _hasRecommendations;

    [ObservableProperty]
    private bool _isPreApplyOpen;

    [ObservableProperty]
    private bool _hasHighRiskOrIrreversiblePending;

    [ObservableProperty]
    private string _preApplyWarningSummary = string.Empty;

    public bool IsCleanupCategorySelected => SelectedCategory?.Category == TweakCategory.Cleanup;
    public int TotalPendingActions => PendingTweakCount + SelectedCleanupCount;
    public bool HasPendingActions => TotalPendingActions > 0;
    public string TotalReclaimableFormatted => CleanupEngine.FormatBytes(TotalReclaimableBytes);

    public string PendingSummaryText =>
        SelectedCleanupCount > 0 && PendingTweakCount > 0
            ? $"{PendingTweakCount} tweak(s) + {SelectedCleanupCount} cleanup target(s) ready"
            : SelectedCleanupCount > 0
                ? $"{SelectedCleanupCount} cleanup target(s) selected ({TotalReclaimableFormatted})"
                : PendingTweakCount > 0
                    ? $"{PendingTweakCount} pending tweak change(s)"
                    : "No pending changes";

    public OptimizeViewModel(
        IWindowsEditionModule editionModule,
        OptimizationEngine engine,
        CleanupEngine cleanupEngine,
        ProfileStore profileStore,
        SettingsStore settingsStore,
        AppLogger logger,
        Action<RestartRequirement> onRestartNeeded,
        Action<int> onPendingCountChanged)
    {
        _editionModule = editionModule;
        _engine = engine;
        _cleanupEngine = cleanupEngine;
        _profileStore = profileStore;
        _settingsStore = settingsStore;
        _logger = logger;
        _onRestartNeeded = onRestartNeeded;
        _onPendingCountChanged = onPendingCountChanged;

        _createRestorePoint = _settingsStore.Load().DefaultCreateRestorePoint;

        InitializeCategories();
        foreach (var preset in _editionModule.GetBuiltInPresets())
        {
            BuiltInPresets.Add(preset);
        }
    }

    public async Task InitializeAsync()
    {
        await RescanAsync();
        await ScanCleanupSizesAsync();
    }

    [RelayCommand]
    private async Task RescanAsync()
    {
        if (IsBusy) return;
        IsBusy = true;
        BusyMessage = "Scanning live Windows state...";
        ProgressValue = 0;
        ProgressMax = 1;

        try
        {
            var states = await _engine.ScanAllStatesAsync(_editionModule);
            if (_allTweaks.Count == 0)
            {
                foreach (var state in states)
                {
                    _allTweaks.Add(new TweakItemViewModel(state, OnItemModified));
                }
            }
            else
            {
                var map = states.ToDictionary(s => s.Definition.Id, StringComparer.OrdinalIgnoreCase);
                foreach (var item in _allTweaks)
                {
                    if (map.TryGetValue(item.Definition.Id, out var fresh))
                    {
                        item.UpdateLiveState(fresh);
                    }
                }
            }

            UpdateOptimizationScore(states);
            RefreshCountsAndFilters();
        }
        finally
        {
            IsBusy = false;
            BusyMessage = string.Empty;
        }
    }

    [RelayCommand]
    private async Task ScanCleanupSizesAsync()
    {
        var targets = _editionModule.GetCleanupTargets();
        var results = await _cleanupEngine.ScanAsync(targets);

        CleanupItems.Clear();
        foreach (var res in results)
        {
            CleanupItems.Add(new CleanupItemViewModel(res, OnCleanupSelectionChanged));
        }

        OnCleanupSelectionChanged();
        RefreshCountsAndFilters(reapplyFilter: false);
        _logger.Info("Cleanup", $"Scanned {CleanupItems.Count} cleanup locations ({TotalReclaimableFormatted} total detected).");
    }

    [RelayCommand]
    private void SelectCategory(CategoryPillViewModel? category)
    {
        if (category is null) return;
        var changed = !ReferenceEquals(SelectedCategory, category);
        SelectedCategory = category;
        foreach (var c in Categories)
        {
            c.IsSelected = ReferenceEquals(c, category);
        }

        OnPropertyChanged(nameof(IsCleanupCategorySelected));
        ApplyFilter();

        if (changed)
        {
            CategoryChanged?.Invoke();
        }
    }

    [RelayCommand]
    private void ToggleScorePanel() => IsScorePanelOpen = !IsScorePanelOpen;

    [RelayCommand]
    private void SelectSafeRecommendations()
    {
        var recIds = ScoreRecommendations.Select(r => r.Id).ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach (var item in _allTweaks)
        {
            if (recIds.Contains(item.Definition.Id))
            {
                item.DesiredApplied = true;
            }
        }

        IsScorePanelOpen = false;
        RefreshCountsAndFilters();
        _logger.Info("Score", $"Queued {recIds.Count} safe recommended optimization(s).");
    }

    [RelayCommand]
    private void ShowPendingOnly()
    {
        SelectedStateFilter = "Pending Changes";
        SearchText = string.Empty;
        ApplyFilter();
    }

    [RelayCommand]
    private void ApplyPreset(PresetProfile? preset)
    {
        if (preset is null) return;

        foreach (var item in _allTweaks)
        {
            if (preset.TweakStates.TryGetValue(item.Definition.Id, out var desired))
            {
                item.DesiredApplied = desired;
            }

            if (preset.OptionValues.TryGetValue(item.Definition.Id, out var opt))
            {
                item.DesiredOptionKey = opt;
            }
        }

        RefreshCountsAndFilters();
        _logger.Info("Preset", $"Loaded preset '{preset.Name}' into pending selection (click Apply Selected to review & execute).");
    }

    [RelayCommand]
    private void ResetPending()
    {
        foreach (var item in _allTweaks)
        {
            item.ResetToLiveState();
        }
        foreach (var clean in CleanupItems)
        {
            clean.IsSelected = false;
        }
        IsPreApplyOpen = false;
        RefreshCountsAndFilters();
    }

    [RelayCommand]
    private void OpenPreApplySummary()
    {
        if (IsBusy || !HasPendingActions) return;

        PreApplyItems.Clear();
        var warningCount = 0;

        foreach (var item in _allTweaks.Where(t => t.IsPendingChange))
        {
            var actionText = item.DesiredApplied ? "ENABLE" : "REVERT";
            var actionHex = item.DesiredApplied ? "#2563EB" : "#64748B";

            string? warnLabel = null;
            var isWarn = false;
            if (item.Definition.RiskLevel == RiskLevel.Advanced)
            {
                warnLabel = "Advanced";
                isWarn = true;
            }
            else if (item.Definition.Reversibility == Reversibility.ReinstallViaStore && item.DesiredApplied)
            {
                warnLabel = "Store Reinstall";
                isWarn = true;
            }
            else if (item.Definition.Reversibility == Reversibility.DestructiveCleanup && item.DesiredApplied)
            {
                warnLabel = "One-Shot";
                isWarn = true;
            }
            else if (item.Definition.RiskLevel == RiskLevel.Moderate)
            {
                warnLabel = "Moderate";
            }

            if (isWarn) warningCount++;

            PreApplyItems.Add(new PreApplyItemViewModel(
                item.Definition.Name,
                actionText,
                actionHex,
                warnLabel,
                isWarn));
        }

        var selectedCleanups = CleanupItems.Where(c => c.IsSelected).ToList();
        foreach (var c in selectedCleanups)
        {
            warningCount++;
            PreApplyItems.Add(new PreApplyItemViewModel(
                c.Target.Name,
                $"CLEAN {c.FormattedSize}",
                "#D97706",
                "Permanent Delete",
                IsWarning: true));
        }

        HasHighRiskOrIrreversiblePending = warningCount > 0;
        PreApplyWarningSummary = warningCount > 0
            ? $"{warningCount} item(s) are Advanced, permanent file cleanups, or require Microsoft Store reinstall if reverted."
            : string.Empty;

        IsPreApplyOpen = true;
    }

    [RelayCommand]
    private void ClosePreApplySummary() => IsPreApplyOpen = false;

    [RelayCommand]
    private async Task ConfirmAndApplyAsync()
    {
        IsPreApplyOpen = false;
        await ApplySelectedAsync();
    }

    [RelayCommand]
    private async Task ApplySelectedAsync()
    {
        if (IsBusy || !HasPendingActions) return;

        var pendingTweaks = _allTweaks
            .Where(t => t.IsPendingChange)
            .Select(t => t.ToLiveState())
            .ToList();

        var selectedCleanup = IsCleanupCategorySelected || SelectedCleanupCount > 0
            ? CleanupItems.Where(c => c.IsSelected).Select(c => c.Target).ToList()
            : new List<CleanupTarget>();

        IsBusy = true;
        ProgressValue = 0;
        ProgressMax = Math.Max(1, pendingTweaks.Count + (selectedCleanup.Count > 0 ? 1 : 0));
        BusyMessage = "Applying selected optimizations...";

        try
        {
            var progress = new Progress<(int Current, int Total, string Label)>(p =>
            {
                ProgressMax = Math.Max(1, p.Total);
                ProgressValue = p.Current;
                BusyMessage = p.Label;
            });

            var result = await _engine.ApplyBatchAsync(
                pendingTweaks,
                selectedCleanup,
                CreateRestorePoint,
                progress);

            if (result.HighestRestartRequirement != RestartRequirement.None)
            {
                _onRestartNeeded(result.HighestRestartRequirement);
            }

            _logger.Success(
                "Batch",
                $"Completed: {result.TweaksAppliedCount} tweak(s) applied, {result.CleanupTargetsRun} cleanup target(s), {CleanupEngine.FormatBytes(result.TotalBytesFreed)} freed.");

            await RescanAsync();
            if (selectedCleanup.Count > 0)
            {
                await ScanCleanupSizesAsync();
            }
        }
        finally
        {
            IsBusy = false;
            BusyMessage = string.Empty;
        }
    }

    [RelayCommand]
    private void ExportProfile()
    {
        var dialog = new SaveFileDialog
        {
            Title = "Export Optiwin Profile",
            Filter = "JSON Profile (*.json)|*.json",
            InitialDirectory = _profileStore.GetDefaultProfilesDirectory(),
            FileName = $"optiwin-profile-{_editionModule.Edition.ToString().ToLowerInvariant()}.json"
        };

        if (dialog.ShowDialog() != true) return;

        var profile = new PresetProfile
        {
            Id = $"custom-{DateTime.Now:yyyyMMddHHmmss}",
            Name = Path.GetFileNameWithoutExtension(dialog.FileName),
            Description = $"Exported from {_editionModule.EditionDisplayName}",
            TargetEdition = _editionModule.Edition,
            TweakStates = _allTweaks.ToDictionary(t => t.Definition.Id, t => t.DesiredApplied, StringComparer.OrdinalIgnoreCase),
            OptionValues = _allTweaks
                .Where(t => !string.IsNullOrWhiteSpace(t.DesiredOptionKey))
                .ToDictionary(t => t.Definition.Id, t => t.DesiredOptionKey!, StringComparer.OrdinalIgnoreCase)
        };

        _profileStore.Export(profile, dialog.FileName);
        _logger.Success("Profile", $"Exported profile -> {dialog.FileName}");
    }

    [RelayCommand]
    private void ImportProfile()
    {
        var dialog = new OpenFileDialog
        {
            Title = "Import Optiwin Profile",
            Filter = "JSON Profile (*.json)|*.json",
            InitialDirectory = _profileStore.GetDefaultProfilesDirectory()
        };

        if (dialog.ShowDialog() != true) return;

        try
        {
            var profile = _profileStore.Import(dialog.FileName);
            ApplyPreset(profile);
        }
        catch (Exception ex)
        {
            _logger.Error("Profile", $"Failed to import profile: {ex.Message}");
        }
    }

    partial void OnSearchTextChanged(string value) => ApplyFilter();
    partial void OnSelectedRiskFilterChanged(string value) => ApplyFilter();
    partial void OnSelectedStateFilterChanged(string value) => ApplyFilter();

    private void UpdateOptimizationScore(IReadOnlyList<TweakLiveState> states)
    {
        var result = OptimizationScoreCalculator.Calculate(_editionModule, states);
        ScorePercent = result.ScorePercent;
        ScoreBadgeText = $"{result.ScorePercent}% Optimized";
        ScoreSummaryText = $"{result.AppliedSafeCount} of {result.TotalSafeCount} Safe baseline optimizations active";

        ScoreRecommendations.Clear();
        foreach (var rec in result.TopRecommendations)
        {
            ScoreRecommendations.Add(rec);
        }
        HasRecommendations = ScoreRecommendations.Count > 0;
    }

    private void InitializeCategories()
    {
        var items = new (TweakCategory Cat, string Title)[]
        {
            (TweakCategory.Bloatware, "Bloatware"),
            (TweakCategory.Privacy, "Privacy & Telemetry"),
            (TweakCategory.Services, "Services"),
            (TweakCategory.Network, "Network & Internet"),
            (TweakCategory.Cleanup, "Storage & Cleanup"),
            (TweakCategory.Performance, "Performance & Gaming"),
            (TweakCategory.UiExplorer, "UI & Explorer"),
            (TweakCategory.WindowsUpdate, "Windows Update")
        };

        foreach (var (cat, title) in items)
        {
            Categories.Add(new CategoryPillViewModel(cat, title));
        }

        SelectedCategory = Categories[0];
        SelectedCategory.IsSelected = true;
    }

    private void OnItemModified() => RefreshCountsAndFilters(reapplyFilter: SelectedStateFilter == "Pending Changes");

    private void OnCleanupSelectionChanged()
    {
        SelectedCleanupCount = CleanupItems.Count(c => c.IsSelected);
        TotalReclaimableBytes = CleanupItems.Sum(c => c.Bytes);
        OnPropertyChanged(nameof(TotalReclaimableFormatted));
        OnPropertyChanged(nameof(TotalPendingActions));
        OnPropertyChanged(nameof(HasPendingActions));
        OnPropertyChanged(nameof(PendingSummaryText));
        if (!HasPendingActions) IsPreApplyOpen = false;
        _onPendingCountChanged(TotalPendingActions);
    }

    private void RefreshCountsAndFilters(bool reapplyFilter = true)
    {
        foreach (var cat in Categories)
        {
            var inCat = _allTweaks.Where(t => t.Definition.Category == cat.Category).ToList();
            cat.TotalCount = cat.Category == TweakCategory.Cleanup
                ? inCat.Count + CleanupItems.Count
                : inCat.Count;
            cat.PendingCount = inCat.Count(t => t.IsPendingChange);
        }

        PendingTweakCount = _allTweaks.Count(t => t.IsPendingChange);
        OnPropertyChanged(nameof(TotalPendingActions));
        OnPropertyChanged(nameof(HasPendingActions));
        OnPropertyChanged(nameof(PendingSummaryText));
        if (!HasPendingActions) IsPreApplyOpen = false;
        _onPendingCountChanged(TotalPendingActions);

        if (reapplyFilter)
        {
            ApplyFilter();
        }
    }

    private void ApplyFilter()
    {
        var query = SearchText.Trim();
        var hasSearch = !string.IsNullOrEmpty(query);

        var source = hasSearch || SelectedStateFilter == "Pending Changes"
            ? _allTweaks.AsEnumerable()
            : _allTweaks.Where(t => SelectedCategory is null || t.Definition.Category == SelectedCategory.Category);

        if (hasSearch)
        {
            source = source.Where(t =>
                t.Definition.Name.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                t.Definition.Description.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                t.Definition.TechnicalDetails.Contains(query, StringComparison.OrdinalIgnoreCase));
        }

        source = SelectedRiskFilter switch
        {
            "Safe" => source.Where(t => t.Definition.RiskLevel == RiskLevel.Safe),
            "Moderate" => source.Where(t => t.Definition.RiskLevel == RiskLevel.Moderate),
            "Advanced" => source.Where(t => t.Definition.RiskLevel == RiskLevel.Advanced),
            _ => source
        };

        source = SelectedStateFilter switch
        {
            "Enabled" => source.Where(t => t.DesiredApplied),
            "Disabled" => source.Where(t => !t.DesiredApplied),
            "Pending Changes" => source.Where(t => t.IsPendingChange),
            _ => source
        };

        FilteredTweaks.Clear();
        foreach (var item in source)
        {
            FilteredTweaks.Add(item);
        }
    }
}

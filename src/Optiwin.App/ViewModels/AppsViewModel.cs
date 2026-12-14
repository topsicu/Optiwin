using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Optiwin.Core.Software;
using Optiwin.Core.Storage;

namespace Optiwin.App.ViewModels;

public sealed partial class SoftwareCategoryPillViewModel : ObservableObject
{
    public SoftwareCategory Category { get; }
    public string Title { get; }

    [ObservableProperty]
    private int _count;

    [ObservableProperty]
    private bool _isSelected;

    public SoftwareCategoryPillViewModel(SoftwareCategory category, string title)
    {
        Category = category;
        Title = title;
    }
}

public sealed partial class CatalogAppItemViewModel : ObservableObject
{
    private readonly Action _onQueueChanged;

    public SoftwareAppDefinition Definition { get; }
    public string WingetId => Definition.WingetId;
    public string Name => Definition.Name;
    public string Description => Definition.Description;

    [ObservableProperty]
    private bool _isInstalled;

    [ObservableProperty]
    private string _installedVersion = string.Empty;

    [ObservableProperty]
    private bool _isQueued;

    public CatalogAppItemViewModel(SoftwareAppDefinition definition, Action onQueueChanged)
    {
        Definition = definition;
        _onQueueChanged = onQueueChanged;
    }

    partial void OnIsQueuedChanged(bool value) => _onQueueChanged();
}

public sealed partial class UpgradeAppItemViewModel : ObservableObject
{
    public WingetPackageEntry Entry { get; }
    public string Name => Entry.Name;
    public string Id => Entry.Id;
    public string VersionTransition => $"{Entry.Version} -> {Entry.AvailableVersion}";

    [ObservableProperty]
    private bool _isSelected = true;

    public UpgradeAppItemViewModel(WingetPackageEntry entry)
    {
        Entry = entry;
    }
}

public sealed partial class WingetSearchItemViewModel : ObservableObject
{
    public WingetPackageEntry Entry { get; }
    public string Name => Entry.Name;
    public string Id => Entry.Id;
    public string Version => Entry.Version;
    public string Source => Entry.Source ?? "winget";

    [ObservableProperty]
    private bool _isInstalled;

    [ObservableProperty]
    private bool _isQueued;

    public WingetSearchItemViewModel(WingetPackageEntry entry, bool isInstalled, bool isQueued)
    {
        Entry = entry;
        _isInstalled = isInstalled;
        _isQueued = isQueued;
    }
}

public sealed partial class AppsViewModel : ObservableObject
{
    private readonly WingetService _winget;
    private readonly AppLogger _logger;
    private readonly List<CatalogAppItemViewModel> _allCatalogApps = new();
    private readonly HashSet<string> _installedIds = new(StringComparer.OrdinalIgnoreCase);
    private bool _initialized;

    public ObservableCollection<SoftwareCategoryPillViewModel> Categories { get; } = new();
    public ObservableCollection<CatalogAppItemViewModel> FilteredCatalogApps { get; } = new();
    public ObservableCollection<UpgradeAppItemViewModel> AvailableUpgrades { get; } = new();
    public ObservableCollection<WingetSearchItemViewModel> SearchResults { get; } = new();

    [ObservableProperty]
    private int _gridColumns = 2;

    [ObservableProperty]
    private string _activeMode = "Catalog";

    [ObservableProperty]
    private SoftwareCategoryPillViewModel? _selectedCategory;

    [ObservableProperty]
    private string _catalogSearchText = string.Empty;

    [ObservableProperty]
    private string _wingetSearchQuery = string.Empty;

    [ObservableProperty]
    private bool _isWingetMissing;

    [ObservableProperty]
    private bool _isBusy;

    [ObservableProperty]
    private string _busyMessage = string.Empty;

    [ObservableProperty]
    private int _progressValue;

    [ObservableProperty]
    private int _progressMax = 1;

    [ObservableProperty]
    private int _queuedCount;

    [ObservableProperty]
    private int _upgradesCount;

    [ObservableProperty]
    private bool _hasUpgrades;

    [ObservableProperty]
    private bool _isSearchEmpty;

    [ObservableProperty]
    private CatalogAppItemViewModel? _pendingUninstallApp;

    public bool IsCatalogMode => ActiveMode == "Catalog";
    public bool IsUpdatesMode => ActiveMode == "Updates";
    public bool IsSearchMode => ActiveMode == "Search";
    public bool HasQueuedApps => QueuedCount > 0;
    public bool HasPendingUninstall => PendingUninstallApp is not null;
    public string PendingUninstallPrompt =>
        PendingUninstallApp is null ? string.Empty : $"Uninstall {PendingUninstallApp.Name} ({PendingUninstallApp.WingetId}) silently via Winget?";
    public string UpdatesTabLabel => UpgradesCount > 0 ? $"Updates ({UpgradesCount})" : "Updates";
    public string QueueSummaryText => QueuedCount > 0
        ? $"{QueuedCount} app(s) queued for silent install"
        : "Select apps to install in batch";

    public AppsViewModel(WingetService winget, AppLogger logger)
    {
        _winget = winget;
        _logger = logger;

        InitializeCategories();
        foreach (var def in SoftwareCatalog.GetAll())
        {
            _allCatalogApps.Add(new CatalogAppItemViewModel(def, OnQueueChanged));
        }

        RefreshCatalogCountsAndFilter();
    }

    public async Task EnsureInitializedAsync()
    {
        if (_initialized) return;
        _initialized = true;
        await RefreshInstalledAsync();
    }

    partial void OnActiveModeChanged(string value)
    {
        OnPropertyChanged(nameof(IsCatalogMode));
        OnPropertyChanged(nameof(IsUpdatesMode));
        OnPropertyChanged(nameof(IsSearchMode));
    }

    partial void OnCatalogSearchTextChanged(string value) => ApplyCatalogFilter();

    partial void OnUpgradesCountChanged(int value)
    {
        HasUpgrades = value > 0;
        OnPropertyChanged(nameof(UpdatesTabLabel));
    }

    partial void OnPendingUninstallAppChanged(CatalogAppItemViewModel? value)
    {
        OnPropertyChanged(nameof(HasPendingUninstall));
        OnPropertyChanged(nameof(PendingUninstallPrompt));
    }

    [RelayCommand]
    private void SwitchMode(string mode) => ActiveMode = mode;

    [RelayCommand]
    private void SelectCategory(SoftwareCategoryPillViewModel? category)
    {
        if (category is null) return;
        SelectedCategory = category;
        foreach (var c in Categories)
        {
            c.IsSelected = ReferenceEquals(c, category);
        }
        ApplyCatalogFilter();
    }

    [RelayCommand]
    private async Task RefreshInstalledAsync()
    {
        if (IsBusy) return;
        IsWingetMissing = !_winget.IsWingetAvailable();
        if (IsWingetMissing) return;

        IsBusy = true;
        BusyMessage = "Scanning installed apps via Winget...";
        ProgressValue = 0;
        ProgressMax = 1;

        try
        {
            var installed = await _winget.ListInstalledAsync();
            _installedIds.Clear();
            var versionMap = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

            foreach (var pkg in installed)
            {
                _installedIds.Add(pkg.Id);
                versionMap[pkg.Id] = pkg.Version;
            }

            foreach (var item in _allCatalogApps)
            {
                if (versionMap.TryGetValue(item.WingetId, out var ver))
                {
                    item.IsInstalled = true;
                    item.InstalledVersion = ver;
                    item.IsQueued = false;
                }
                else
                {
                    item.IsInstalled = false;
                    item.InstalledVersion = string.Empty;
                }
            }

            _logger.Info("Apps", $"Winget scan complete: {installed.Count} package(s) detected.");
            OnQueueChanged();
        }
        finally
        {
            IsBusy = false;
            BusyMessage = string.Empty;
        }
    }

    [RelayCommand]
    private async Task CheckUpdatesAsync()
    {
        if (IsBusy) return;
        IsWingetMissing = !_winget.IsWingetAvailable();
        if (IsWingetMissing) return;

        IsBusy = true;
        BusyMessage = "Checking Winget updates...";
        ProgressValue = 0;
        ProgressMax = 1;

        try
        {
            var upgrades = await _winget.CheckUpgradesAsync();
            AvailableUpgrades.Clear();
            foreach (var upg in upgrades)
            {
                AvailableUpgrades.Add(new UpgradeAppItemViewModel(upg));
            }

            UpgradesCount = AvailableUpgrades.Count;
            ActiveMode = "Updates";
        }
        finally
        {
            IsBusy = false;
            BusyMessage = string.Empty;
        }
    }

    [RelayCommand]
    private async Task SearchWingetAsync()
    {
        if (IsBusy || string.IsNullOrWhiteSpace(WingetSearchQuery)) return;
        IsWingetMissing = !_winget.IsWingetAvailable();
        if (IsWingetMissing) return;

        IsBusy = true;
        BusyMessage = $"Searching Winget for '{WingetSearchQuery.Trim()}'...";

        try
        {
            var results = await _winget.SearchAsync(WingetSearchQuery);
            SearchResults.Clear();
            foreach (var r in results)
            {
                SearchResults.Add(new WingetSearchItemViewModel(
                    r,
                    _installedIds.Contains(r.Id),
                    false));
            }
            IsSearchEmpty = SearchResults.Count == 0;
        }
        finally
        {
            IsBusy = false;
            BusyMessage = string.Empty;
        }
    }

    [RelayCommand]
    private async Task InstallSearchItemAsync(WingetSearchItemViewModel? item)
    {
        if (item is null || IsBusy) return;
        IsBusy = true;
        ProgressValue = 0;
        ProgressMax = 1;
        BusyMessage = $"Installing {item.Name}...";

        try
        {
            var progress = new Progress<(int Current, int Total, string Label)>(p =>
            {
                ProgressMax = Math.Max(1, p.Total);
                ProgressValue = p.Current;
                BusyMessage = p.Label;
            });

            var res = await _winget.InstallBatchAsync([(item.Id, item.Name)], progress);
            if (res.Succeeded > 0)
            {
                item.IsInstalled = true;
                await RefreshInstalledAsync();
            }
        }
        finally
        {
            IsBusy = false;
            BusyMessage = string.Empty;
        }
    }

    [RelayCommand]
    private void ClearQueue()
    {
        foreach (var app in _allCatalogApps)
        {
            app.IsQueued = false;
        }
        OnQueueChanged();
    }

    [RelayCommand]
    private async Task InstallQueuedAsync()
    {
        if (IsBusy || !HasQueuedApps) return;
        var targets = _allCatalogApps
            .Where(a => a.IsQueued)
            .Select(a => (a.WingetId, a.Name))
            .ToList();

        IsBusy = true;
        ProgressValue = 0;
        ProgressMax = Math.Max(1, targets.Count);
        BusyMessage = "Starting batch installation...";

        try
        {
            var progress = new Progress<(int Current, int Total, string Label)>(p =>
            {
                ProgressMax = Math.Max(1, p.Total);
                ProgressValue = p.Current;
                BusyMessage = p.Label;
            });

            var result = await _winget.InstallBatchAsync(targets, progress);
            _logger.Success("Apps", $"Batch install finished: {result.Succeeded} succeeded, {result.Failed} failed.");
        }
        finally
        {
            IsBusy = false;
            BusyMessage = string.Empty;
        }

        await RefreshInstalledAsync();
    }

    [RelayCommand]
    private async Task UpgradeSelectedAsync()
    {
        if (IsBusy) return;
        var targets = AvailableUpgrades
            .Where(u => u.IsSelected)
            .Select(u => (u.Id, u.Name))
            .ToList();

        if (targets.Count == 0) return;

        await RunUpgradeBatchAsync(targets);
    }

    [RelayCommand]
    private async Task UpgradeAllAsync()
    {
        if (IsBusy || AvailableUpgrades.Count == 0) return;
        var targets = AvailableUpgrades.Select(u => (u.Id, u.Name)).ToList();
        await RunUpgradeBatchAsync(targets);
    }

    [RelayCommand]
    private void RequestUninstall(CatalogAppItemViewModel? item)
    {
        if (item is null || IsBusy || !item.IsInstalled) return;
        PendingUninstallApp = item;
    }

    [RelayCommand]
    private void CancelUninstall() => PendingUninstallApp = null;

    [RelayCommand]
    private async Task ConfirmUninstallAsync()
    {
        var target = PendingUninstallApp;
        PendingUninstallApp = null;
        if (target is null || IsBusy) return;

        IsBusy = true;
        ProgressValue = 0;
        ProgressMax = 1;
        BusyMessage = $"Uninstalling {target.Name}...";

        try
        {
            await _winget.UninstallAsync(target.WingetId, target.Name);
        }
        finally
        {
            IsBusy = false;
            BusyMessage = string.Empty;
        }

        await RefreshInstalledAsync();
    }

    private async Task RunUpgradeBatchAsync(IReadOnlyList<(string Id, string Name)> targets)
    {
        IsBusy = true;
        ProgressValue = 0;
        ProgressMax = Math.Max(1, targets.Count);
        BusyMessage = "Updating selected applications...";

        try
        {
            var progress = new Progress<(int Current, int Total, string Label)>(p =>
            {
                ProgressMax = Math.Max(1, p.Total);
                ProgressValue = p.Current;
                BusyMessage = p.Label;
            });

            var result = await _winget.UpgradeBatchAsync(targets, progress);
            _logger.Success("Apps", $"Updates complete: {result.Succeeded} updated, {result.Failed} failed.");
        }
        finally
        {
            IsBusy = false;
            BusyMessage = string.Empty;
        }

        await CheckUpdatesAsync();
    }

    private void InitializeCategories()
    {
        var items = new (SoftwareCategory Cat, string Title)[]
        {
            (SoftwareCategory.Browsers, "Browsers"),
            (SoftwareCategory.Gaming, "Gaming"),
            (SoftwareCategory.Communication, "Communication"),
            (SoftwareCategory.Media, "Media & Creative"),
            (SoftwareCategory.Utilities, "Utilities"),
            (SoftwareCategory.DevRuntimes, "Dev & Runtimes")
        };

        foreach (var (cat, title) in items)
        {
            Categories.Add(new SoftwareCategoryPillViewModel(cat, title));
        }

        SelectedCategory = Categories[0];
        SelectedCategory.IsSelected = true;
    }

    private void OnQueueChanged()
    {
        QueuedCount = _allCatalogApps.Count(a => a.IsQueued);
        OnPropertyChanged(nameof(HasQueuedApps));
        OnPropertyChanged(nameof(QueueSummaryText));
    }

    private void RefreshCatalogCountsAndFilter()
    {
        foreach (var cat in Categories)
        {
            cat.Count = _allCatalogApps.Count(a => a.Definition.Category == cat.Category);
        }
        ApplyCatalogFilter();
    }

    private void ApplyCatalogFilter()
    {
        var q = CatalogSearchText.Trim();
        var hasSearch = !string.IsNullOrEmpty(q);

        var source = hasSearch
            ? _allCatalogApps.AsEnumerable()
            : _allCatalogApps.Where(a => SelectedCategory is null || a.Definition.Category == SelectedCategory.Category);

        if (hasSearch)
        {
            source = source.Where(a =>
                a.Name.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                a.Description.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                a.WingetId.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                a.Definition.Tags.Contains(q, StringComparison.OrdinalIgnoreCase));
        }

        FilteredCatalogApps.Clear();
        foreach (var item in source)
        {
            FilteredCatalogApps.Add(item);
        }
    }
}

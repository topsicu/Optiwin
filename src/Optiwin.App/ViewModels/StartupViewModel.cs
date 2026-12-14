using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Optiwin.Core.Startup;

namespace Optiwin.App.ViewModels;

public sealed partial class StartupItemViewModel : ObservableObject
{
    private readonly Func<StartupItemViewModel, bool, Task> _onToggledAsync;
    private bool _suppressToggle;

    public StartupEntry Entry { get; }
    public string Name => Entry.Name;
    public string SourceDisplayName => Entry.SourceDisplayName;
    public string Command => Entry.Command;
    public string ExecutableDisplay => string.IsNullOrWhiteSpace(Entry.ExecutablePath) ? Entry.Command : Entry.ExecutablePath;
    public StartupSourceKind Source => Entry.Source;

    [ObservableProperty]
    private bool _isEnabled;

    public StartupItemViewModel(
        StartupEntry entry,
        Func<StartupItemViewModel, bool, Task> onToggledAsync)
    {
        Entry = entry;
        _onToggledAsync = onToggledAsync;
        _suppressToggle = true;
        _isEnabled = entry.IsEnabled;
        _suppressToggle = false;
    }

    public void SetEnabledSilent(bool enabled)
    {
        _suppressToggle = true;
        IsEnabled = enabled;
        _suppressToggle = false;
    }

    partial void OnIsEnabledChanged(bool value)
    {
        if (_suppressToggle) return;
        _ = _onToggledAsync(this, value);
    }
}

public sealed partial class StartupViewModel : ObservableObject
{
    private readonly StartupManagerService _startupService;
    private readonly List<StartupItemViewModel> _allItems = new();
    private bool _initialized;

    public ObservableCollection<StartupItemViewModel> FilteredItems { get; } = new();

    public IReadOnlyList<string> SourceFilterOptions { get; } =
        ["All Sources", "Registry", "Startup Folder", "Scheduled Tasks"];

    public IReadOnlyList<string> StateFilterOptions { get; } =
        ["All States", "Enabled", "Disabled"];

    [ObservableProperty]
    private string _searchText = string.Empty;

    [ObservableProperty]
    private string _selectedSourceFilter = "All Sources";

    [ObservableProperty]
    private string _selectedStateFilter = "All States";

    [ObservableProperty]
    private bool _isBusy;

    [ObservableProperty]
    private string _summaryBadgeText = "0 startup items";

    [ObservableProperty]
    private bool _isEmpty;

    [ObservableProperty]
    private StartupItemViewModel? _pendingDeleteItem;

    public bool HasPendingDelete => PendingDeleteItem is not null;
    public string PendingDeletePrompt => PendingDeleteItem is null
        ? string.Empty
        : $"Delete '{PendingDeleteItem.Name}' from {PendingDeleteItem.SourceDisplayName}? (Registry items are backed up to JSON first.)";

    public StartupViewModel(StartupManagerService startupService)
    {
        _startupService = startupService;
    }

    public async Task EnsureInitializedAsync()
    {
        if (_initialized) return;
        _initialized = true;
        await ScanAsync();
    }

    partial void OnSearchTextChanged(string value) => ApplyFilter();
    partial void OnSelectedSourceFilterChanged(string value) => ApplyFilter();
    partial void OnSelectedStateFilterChanged(string value) => ApplyFilter();

    partial void OnPendingDeleteItemChanged(StartupItemViewModel? value)
    {
        OnPropertyChanged(nameof(HasPendingDelete));
        OnPropertyChanged(nameof(PendingDeletePrompt));
    }

    [RelayCommand]
    private async Task ScanAsync()
    {
        if (IsBusy) return;
        IsBusy = true;

        try
        {
            var entries = await _startupService.ScanAsync();
            _allItems.Clear();
            foreach (var entry in entries)
            {
                _allItems.Add(new StartupItemViewModel(entry, OnItemToggledAsync));
            }

            UpdateSummary();
            ApplyFilter();
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private void OpenLocation(StartupItemViewModel? item)
    {
        if (item is null) return;
        _startupService.OpenFileLocation(item.Entry);
    }

    [RelayCommand]
    private void RequestDelete(StartupItemViewModel? item)
    {
        if (item is null || IsBusy) return;
        PendingDeleteItem = item;
    }

    [RelayCommand]
    private void CancelDelete() => PendingDeleteItem = null;

    [RelayCommand]
    private async Task ConfirmDeleteAsync()
    {
        var item = PendingDeleteItem;
        PendingDeleteItem = null;
        if (item is null || IsBusy) return;

        IsBusy = true;
        try
        {
            if (await _startupService.DeleteEntryAsync(item.Entry))
            {
                _allItems.Remove(item);
                UpdateSummary();
                ApplyFilter();
            }
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task OnItemToggledAsync(StartupItemViewModel item, bool newState)
    {
        if (IsBusy)
        {
            item.SetEnabledSilent(!newState);
            return;
        }

        IsBusy = true;
        try
        {
            await _startupService.SetEnabledAsync(item.Entry, newState);
            UpdateSummary();
        }
        catch
        {
            item.SetEnabledSilent(!newState);
        }
        finally
        {
            IsBusy = false;
        }
    }

    private void UpdateSummary()
    {
        var enabled = _allItems.Count(i => i.IsEnabled);
        var disabled = _allItems.Count - enabled;
        SummaryBadgeText = $"{enabled} Enabled · {disabled} Disabled · {_allItems.Count} Total";
    }

    private void ApplyFilter()
    {
        var q = SearchText.Trim();
        var source = _allItems.AsEnumerable();

        if (!string.IsNullOrEmpty(q))
        {
            source = source.Where(i =>
                i.Name.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                i.Command.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                i.SourceDisplayName.Contains(q, StringComparison.OrdinalIgnoreCase));
        }

        source = SelectedSourceFilter switch
        {
            "Registry" => source.Where(i => i.Source is StartupSourceKind.RegistryCurrentUser or StartupSourceKind.RegistryLocalMachine or StartupSourceKind.RegistryWow6432),
            "Startup Folder" => source.Where(i => i.Source is StartupSourceKind.StartupFolderUser or StartupSourceKind.StartupFolderCommon),
            "Scheduled Tasks" => source.Where(i => i.Source == StartupSourceKind.ScheduledTaskLogon),
            _ => source
        };

        source = SelectedStateFilter switch
        {
            "Enabled" => source.Where(i => i.IsEnabled),
            "Disabled" => source.Where(i => !i.IsEnabled),
            _ => source
        };

        FilteredItems.Clear();
        foreach (var item in source)
        {
            FilteredItems.Add(item);
        }

        IsEmpty = FilteredItems.Count == 0;
    }
}

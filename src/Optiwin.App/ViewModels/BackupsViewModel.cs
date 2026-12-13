using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Optiwin.Core.Engine;
using Optiwin.Core.Models;
using Optiwin.Core.Storage;

namespace Optiwin.App.ViewModels;

public sealed class BackupSnapshotViewModel
{
    public BackupSnapshot Model { get; }
    public string Id => Model.Id;
    public string CreatedDisplay => Model.CreatedUtc.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss");
    public string EditionBadge => $"{Model.OsEdition} (Build {Model.OsBuild})";
    public string TweaksSummary => Model.AppliedTweakNames.Count > 0
        ? string.Join(", ", Model.AppliedTweakNames)
        : "Manual snapshot";
    public int EntryCount => Model.Entries.Count;
    public IReadOnlyList<string> EntrySummaries => Model.Entries.Select(e => e.Summary).ToList();

    public BackupSnapshotViewModel(BackupSnapshot model)
    {
        Model = model;
    }
}

public sealed partial class BackupsViewModel : ObservableObject
{
    private readonly BackupStore _backupStore;
    private readonly OptimizationEngine _engine;
    private readonly AppLogger _logger;
    private readonly Func<Task> _onRestoredAsync;

    public ObservableCollection<BackupSnapshotViewModel> Snapshots { get; } = new();

    [ObservableProperty]
    private bool _isBusy;

    [ObservableProperty]
    private bool _isEmpty = true;

    public BackupsViewModel(
        BackupStore backupStore,
        OptimizationEngine engine,
        AppLogger logger,
        Func<Task> onRestoredAsync)
    {
        _backupStore = backupStore;
        _engine = engine;
        _logger = logger;
        _onRestoredAsync = onRestoredAsync;
        Refresh();
    }

    [RelayCommand]
    public void Refresh()
    {
        Snapshots.Clear();
        foreach (var snap in _backupStore.ListSnapshots())
        {
            Snapshots.Add(new BackupSnapshotViewModel(snap));
        }

        IsEmpty = Snapshots.Count == 0;
    }

    [RelayCommand]
    private async Task RestoreAsync(BackupSnapshotViewModel? item)
    {
        if (item is null || IsBusy) return;
        IsBusy = true;

        try
        {
            await _engine.RestoreSnapshotAsync(item.Model);
            await _onRestoredAsync();
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private void Delete(BackupSnapshotViewModel? item)
    {
        if (item is null || IsBusy) return;
        if (_backupStore.DeleteById(item.Id))
        {
            _logger.Info("Backup", $"Deleted snapshot {item.Id}");
            Refresh();
        }
    }
}

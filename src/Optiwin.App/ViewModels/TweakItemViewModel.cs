using CommunityToolkit.Mvvm.ComponentModel;
using Optiwin.Core.Models;

namespace Optiwin.App.ViewModels;

public sealed partial class TweakItemViewModel : ObservableObject
{
    private readonly Action _onChanged;

    public TweakDefinition Definition { get; }

    [ObservableProperty]
    private bool _isCurrentlyApplied;

    [ObservableProperty]
    private bool _desiredApplied;

    [ObservableProperty]
    private string? _currentOptionKey;

    [ObservableProperty]
    private string? _desiredOptionKey;

    public bool HasOptions => Definition.Options is { Count: > 0 };
    public bool IsNonReversibleViaJson => Definition.Reversibility != Reversibility.FullBackup;
    public string ReversibilityBadgeText => Definition.Reversibility switch
    {
        Reversibility.ReinstallViaStore => "Store Reinstall",
        Reversibility.DestructiveCleanup => "One-Shot",
        _ => string.Empty
    };

    public bool IsPendingChange =>
        IsCurrentlyApplied != DesiredApplied ||
        !string.Equals(CurrentOptionKey, DesiredOptionKey, StringComparison.Ordinal);

    public TweakItemViewModel(TweakLiveState state, Action onChanged)
    {
        Definition = state.Definition;
        _isCurrentlyApplied = state.IsCurrentlyApplied;
        _desiredApplied = state.DesiredApplied;
        _currentOptionKey = state.CurrentOptionKey ?? Definition.DefaultOptionKey;
        _desiredOptionKey = state.DesiredOptionKey ?? Definition.DefaultOptionKey;
        _onChanged = onChanged;
    }

    public void UpdateLiveState(TweakLiveState state)
    {
        IsCurrentlyApplied = state.IsCurrentlyApplied;
        DesiredApplied = state.DesiredApplied;
        CurrentOptionKey = state.CurrentOptionKey ?? Definition.DefaultOptionKey;
        DesiredOptionKey = state.DesiredOptionKey ?? Definition.DefaultOptionKey;
        OnPropertyChanged(nameof(IsPendingChange));
    }

    public void ResetToLiveState()
    {
        DesiredApplied = IsCurrentlyApplied;
        DesiredOptionKey = CurrentOptionKey;
        OnPropertyChanged(nameof(IsPendingChange));
        _onChanged();
    }

    public TweakLiveState ToLiveState() => new()
    {
        Definition = Definition,
        IsCurrentlyApplied = IsCurrentlyApplied,
        DesiredApplied = DesiredApplied,
        CurrentOptionKey = CurrentOptionKey,
        DesiredOptionKey = DesiredOptionKey
    };

    partial void OnDesiredAppliedChanged(bool value)
    {
        OnPropertyChanged(nameof(IsPendingChange));
        _onChanged();
    }

    partial void OnDesiredOptionKeyChanged(string? value)
    {
        OnPropertyChanged(nameof(IsPendingChange));
        _onChanged();
    }
}

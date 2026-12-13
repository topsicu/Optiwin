using CommunityToolkit.Mvvm.ComponentModel;
using Optiwin.Core.Engine;
using Optiwin.Core.Models;

namespace Optiwin.App.ViewModels;

public sealed partial class CleanupItemViewModel : ObservableObject
{
    private readonly Action _onSelectionChanged;

    public CleanupTarget Target { get; }

    [ObservableProperty]
    private long _bytes;

    [ObservableProperty]
    private int _fileCount;

    [ObservableProperty]
    private bool _isSelected;

    public string FormattedSize => CleanupEngine.FormatBytes(Bytes);
    public string PathsSummary => Target.Paths.Count > 0
        ? string.Join(Environment.NewLine, Target.Paths)
        : "Windows Recycle Bin across fixed drives";

    public CleanupItemViewModel(CleanupScanResult result, Action onSelectionChanged)
    {
        Target = result.Target;
        _bytes = result.Bytes;
        _fileCount = result.FileCount;
        _isSelected = result.IsSelected;
        _onSelectionChanged = onSelectionChanged;
    }

    partial void OnBytesChanged(long value) => OnPropertyChanged(nameof(FormattedSize));

    partial void OnIsSelectedChanged(bool value) => _onSelectionChanged();
}

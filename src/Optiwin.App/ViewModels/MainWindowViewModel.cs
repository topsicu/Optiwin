using System.Collections.ObjectModel;
using System.IO;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Win32;
using Optiwin.App.Navigation;
using Optiwin.Core.Engine;
using Optiwin.Core.Models;
using Optiwin.Core.Storage;
using Wpf.Ui.Controls;

namespace Optiwin.App.ViewModels;

public sealed partial class SidebarTabItem : ObservableObject
{
    public IAppTab Tab { get; }
    public string Id => Tab.Id;
    public string Title => Tab.Title;
    public SymbolRegular Icon => Tab.Icon;

    [ObservableProperty]
    private bool _isSelected;

    public SidebarTabItem(IAppTab tab)
    {
        Tab = tab;
    }
}

public sealed partial class MainWindowViewModel : ObservableObject
{
    private readonly IServiceProvider _services;
    private readonly AppLogger _logger;
    private readonly ExplorerHelper _explorer;
    private readonly SettingsStore _settingsStore;

    public SystemSnapshotInfo SystemInfo { get; }
    public ObservableCollection<SidebarTabItem> PrimaryTabs { get; } = new();
    public ObservableCollection<SidebarTabItem> FooterTabs { get; } = new();
    public ObservableCollection<LogEntry> LogEntries { get; } = new();

    [ObservableProperty]
    private SidebarTabItem? _selectedTab;

    [ObservableProperty]
    private object? _currentView;

    [ObservableProperty]
    private int _pendingChangesCount;

    [ObservableProperty]
    private bool _isConsoleExpanded;

    [ObservableProperty]
    private bool _showRestartBanner;

    [ObservableProperty]
    private bool _canRestartExplorer;

    [ObservableProperty]
    private string _restartBannerMessage = string.Empty;

    [ObservableProperty]
    private bool _isDarkTheme;

    public string HeaderEditionBadge => $"{SystemInfo.EditionDisplayName} • Build {SystemInfo.BuildNumber}";
    public string HeaderShortEdition =>
        $"{(SystemInfo.Edition == WindowsEdition.Windows11 ? "Win 11" : "Win 10")} • {SystemInfo.BuildNumber}";
    public string HeaderShortRam => $"{SystemInfo.AvailableRamGb:F1}/{SystemInfo.TotalRamGb:F1} GB RAM";
    public string HeaderAdminBadge => SystemInfo.IsElevated ? "Administrator" : "Standard User";
    public string HeaderHardwareSummary => $"{ShortenCpu(SystemInfo.CpuName)} • {SystemInfo.AvailableRamGb:F1}/{SystemInfo.TotalRamGb:F1} GB RAM free";

    public MainWindowViewModel(
        IServiceProvider services,
        SystemSnapshotInfo systemInfo,
        IEnumerable<IAppTab> tabs,
        AppLogger logger,
        ExplorerHelper explorer,
        SettingsStore settingsStore)
    {
        _services = services;
        SystemInfo = systemInfo;
        _logger = logger;
        _explorer = explorer;
        _settingsStore = settingsStore;
        _isDarkTheme = _settingsStore.Load().IsDarkTheme;

        foreach (var tab in tabs.OrderBy(t => t.Order))
        {
            var item = new SidebarTabItem(tab);
            if (tab.Placement == TabPlacement.Primary)
                PrimaryTabs.Add(item);
            else
                FooterTabs.Add(item);
        }

        _logger.EntryLogged += entry =>
        {
            Application.Current?.Dispatcher.BeginInvoke(() => LogEntries.Add(entry));
        };
    }

    public async Task InitializeAsync()
    {
        if (PrimaryTabs.Count > 0)
        {
            SelectTab(PrimaryTabs[0]);
        }

        var optimizeVm = _services.GetRequiredService<OptimizeViewModel>();
        await optimizeVm.InitializeAsync();
    }

    [RelayCommand]
    private void SelectTab(SidebarTabItem? item)
    {
        if (item is null) return;
        foreach (var t in PrimaryTabs.Concat(FooterTabs))
        {
            t.IsSelected = ReferenceEquals(t, item);
        }

        SelectedTab = item;
        CurrentView = _services.GetRequiredService(item.Tab.ViewType);

        if (item.Id == "backups")
        {
            _services.GetRequiredService<BackupsViewModel>().Refresh();
        }
        else if (item.Id == "apps")
        {
            _ = _services.GetRequiredService<AppsViewModel>().EnsureInitializedAsync();
        }
        else if (item.Id == "startup")
        {
            _ = _services.GetRequiredService<StartupViewModel>().EnsureInitializedAsync();
        }
    }

    [RelayCommand]
    private void ToggleTheme()
    {
        var settingsVm = _services.GetRequiredService<SettingsViewModel>();
        settingsVm.IsDarkTheme = !settingsVm.IsDarkTheme;
        IsDarkTheme = settingsVm.IsDarkTheme;
    }

    [RelayCommand]
    private void ToggleConsole() => IsConsoleExpanded = !IsConsoleExpanded;

    [RelayCommand]
    private void ClearLogs()
    {
        _logger.Clear();
        LogEntries.Clear();
    }

    [RelayCommand]
    private void ExportLogs()
    {
        var dialog = new SaveFileDialog
        {
            Title = "Export Optiwin Console Log",
            Filter = "Log file (*.log)|*.log|Text file (*.txt)|*.txt",
            FileName = $"optiwin-log-{DateTime.Now:yyyyMMdd-HHmmss}.log"
        };

        if (dialog.ShowDialog() != true) return;
        File.WriteAllLines(dialog.FileName, LogEntries.Select(e => e.FormattedLine));
        _logger.Success("Log", $"Exported log to {dialog.FileName}");
    }

    [RelayCommand]
    private async Task RestartExplorerAsync()
    {
        await _explorer.RestartExplorerAsync();
        ShowRestartBanner = false;
    }

    [RelayCommand]
    private void DismissRestartBanner() => ShowRestartBanner = false;

    public void NotifyRestartRequired(RestartRequirement req)
    {
        if (req == RestartRequirement.ExplorerRestart)
        {
            CanRestartExplorer = true;
            RestartBannerMessage = "Explorer UI tweaks were applied. Restart Explorer to see changes immediately.";
            ShowRestartBanner = true;
        }
        else if (req == RestartRequirement.SystemReboot)
        {
            CanRestartExplorer = false;
            RestartBannerMessage = "One or more applied changes (e.g. HAGS or Winsock reset) require a full Windows reboot to take effect.";
            ShowRestartBanner = true;
        }
    }

    public void UpdatePendingCount(int count) => PendingChangesCount = count;

    private static string ShortenCpu(string cpu)
    {
        var cleaned = cpu
            .Replace("(R)", string.Empty, StringComparison.OrdinalIgnoreCase)
            .Replace("(TM)", string.Empty, StringComparison.OrdinalIgnoreCase)
            .Replace("CPU", string.Empty, StringComparison.OrdinalIgnoreCase)
            .Trim();
        return cleaned.Length > 34 ? cleaned[..34] + "..." : cleaned;
    }
}

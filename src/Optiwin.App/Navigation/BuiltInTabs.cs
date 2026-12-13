using Optiwin.App.ViewModels;
using Optiwin.App.Views;
using Wpf.Ui.Controls;

namespace Optiwin.App.Navigation;

public sealed class OptimizeTab : IAppTab
{
    public string Id => "optimize";
    public string Title => "Optimize";
    public SymbolRegular Icon => SymbolRegular.Flash24;
    public int Order => 0;
    public TabPlacement Placement => TabPlacement.Primary;
    public Type ViewModelType => typeof(OptimizeViewModel);
    public Type ViewType => typeof(OptimizeView);
}

public sealed class BackupsTab : IAppTab
{
    public string Id => "backups";
    public string Title => "Backups & Undo";
    public SymbolRegular Icon => SymbolRegular.History24;
    public int Order => 1;
    public TabPlacement Placement => TabPlacement.Primary;
    public Type ViewModelType => typeof(BackupsViewModel);
    public Type ViewType => typeof(BackupsView);
}

public sealed class SettingsTab : IAppTab
{
    public string Id => "settings";
    public string Title => "Settings";
    public SymbolRegular Icon => SymbolRegular.Settings24;
    public int Order => 100;
    public TabPlacement Placement => TabPlacement.Footer;
    public Type ViewModelType => typeof(SettingsViewModel);
    public Type ViewType => typeof(SettingsView);
}

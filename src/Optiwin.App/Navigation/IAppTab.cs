using Wpf.Ui.Controls;

namespace Optiwin.App.Navigation;

public enum TabPlacement
{
    Primary,
    Footer
}

public interface IAppTab
{
    string Id { get; }
    string Title { get; }
    SymbolRegular Icon { get; }
    int Order { get; }
    TabPlacement Placement { get; }
    Type ViewModelType { get; }
    Type ViewType { get; }
}

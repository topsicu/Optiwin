using System.Windows.Controls;
using Optiwin.App.ViewModels;

namespace Optiwin.App.Views;

public partial class SettingsView : UserControl
{
    public SettingsView(SettingsViewModel viewModel)
    {
        DataContext = viewModel;
        InitializeComponent();
    }
}

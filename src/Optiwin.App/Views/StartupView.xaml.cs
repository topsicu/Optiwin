using System.Windows.Controls;
using Optiwin.App.ViewModels;

namespace Optiwin.App.Views;

public partial class StartupView : UserControl
{
    public StartupView(StartupViewModel viewModel)
    {
        DataContext = viewModel;
        InitializeComponent();
    }
}

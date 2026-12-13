using System.Windows.Controls;
using Optiwin.App.ViewModels;

namespace Optiwin.App.Views;

public partial class OptimizeView : UserControl
{
    public OptimizeView(OptimizeViewModel viewModel)
    {
        DataContext = viewModel;
        InitializeComponent();
    }
}

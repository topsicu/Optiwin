using System.Windows.Controls;
using Optiwin.App.ViewModels;

namespace Optiwin.App.Views;

public partial class BackupsView : UserControl
{
    public BackupsView(BackupsViewModel viewModel)
    {
        DataContext = viewModel;
        InitializeComponent();
    }
}

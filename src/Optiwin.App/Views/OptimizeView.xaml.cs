using System.Windows.Controls;
using System.Windows.Input;
using Optiwin.App.ViewModels;

namespace Optiwin.App.Views;

public partial class OptimizeView : UserControl
{
    public OptimizeView(OptimizeViewModel viewModel)
    {
        DataContext = viewModel;
        InitializeComponent();
    }

    private void CategoryScrollViewer_PreviewMouseWheel(object sender, MouseWheelEventArgs e)
    {
        if (sender is ScrollViewer sv && sv.ScrollableWidth > 0)
        {
            sv.ScrollToHorizontalOffset(Math.Clamp(sv.HorizontalOffset - e.Delta * 0.65, 0, sv.ScrollableWidth));
            e.Handled = true;
        }
    }
}

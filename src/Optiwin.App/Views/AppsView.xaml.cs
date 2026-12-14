using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Optiwin.App.ViewModels;

namespace Optiwin.App.Views;

public partial class AppsView : UserControl
{
    private readonly AppsViewModel _viewModel;

    public AppsView(AppsViewModel viewModel)
    {
        _viewModel = viewModel;
        DataContext = viewModel;
        InitializeComponent();

        SizeChanged += OnViewSizeChanged;
    }

    private void OnViewSizeChanged(object sender, SizeChangedEventArgs e)
    {
        _viewModel.GridColumns = ActualWidth >= 1060 ? 2 : 1;
    }

    private void CategoryScrollViewer_PreviewMouseWheel(object sender, MouseWheelEventArgs e)
    {
        if (sender is ScrollViewer sv && sv.ScrollableWidth > 0)
        {
            sv.ScrollToHorizontalOffset(Math.Clamp(sv.HorizontalOffset - e.Delta * 0.65, 0, sv.ScrollableWidth));
            e.Handled = true;
        }
    }

    private void SearchBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter && _viewModel.SearchWingetCommand.CanExecute(null))
        {
            _ = _viewModel.SearchWingetCommand.ExecuteAsync(null);
        }
    }
}

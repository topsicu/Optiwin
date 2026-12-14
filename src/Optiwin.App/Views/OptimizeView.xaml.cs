using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media.Animation;
using Optiwin.App.ViewModels;

namespace Optiwin.App.Views;

public partial class OptimizeView : UserControl
{
    private readonly OptimizeViewModel _viewModel;

    public OptimizeView(OptimizeViewModel viewModel)
    {
        _viewModel = viewModel;
        DataContext = viewModel;
        InitializeComponent();

        SizeChanged += OnViewSizeChanged;
        _viewModel.CategoryChanged += PlayCategoryTransition;
    }

    private void OnViewSizeChanged(object sender, SizeChangedEventArgs e)
    {
        _viewModel.TweakGridColumns = ActualWidth >= 1060 ? 2 : 1;
    }

    private void PlayCategoryTransition()
    {
        var anim = new DoubleAnimation(0.25, 1.0, TimeSpan.FromMilliseconds(160))
        {
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
        };
        CategoryContentHost.BeginAnimation(OpacityProperty, anim);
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

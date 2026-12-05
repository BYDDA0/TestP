using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using TestP.Models;
using TestP.ViewModels;

namespace TestP.Views;

public partial class PlansView : UserControl
{
    private readonly PlansViewModel _viewModel;

    public PlansView(PlansViewModel viewModel, bool embedded = false)
    {
        InitializeComponent();
        _viewModel = viewModel;
        DataContext = viewModel;

        if (embedded)
        {
            PageHeader.Visibility = System.Windows.Visibility.Collapsed;
            RootGrid.Margin = new Thickness(0);
            ProjectColumn.Visibility = System.Windows.Visibility.Collapsed;
        }
    }

    private void PlansGrid_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (PlansGrid.SelectedItem is not TestPlan plan)
            return;

        if (_viewModel.EditPlanCommand.CanExecute(plan))
            _viewModel.EditPlanCommand.Execute(plan);
    }
}

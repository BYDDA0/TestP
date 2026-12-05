using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using TestP.Models;
using TestP.ViewModels;

namespace TestP.Views;

public partial class SuitesView : UserControl
{
    private readonly SuitesViewModel _viewModel;

    public SuitesView(SuitesViewModel viewModel, bool embedded = false)
    {
        InitializeComponent();
        _viewModel = viewModel;
        DataContext = viewModel;

        if (embedded)
        {
            PageHeader.Visibility = System.Windows.Visibility.Collapsed;
            RootGrid.Margin = new Thickness(0);
            IdColumn.Visibility = System.Windows.Visibility.Collapsed;
        }
    }

    private void SuitesTree_SelectedItemChanged(object sender, RoutedPropertyChangedEventArgs<object> e) =>
        _viewModel.SelectNode(e.NewValue as SuiteNode);

    private void CasesGrid_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (CasesGrid.SelectedItem is not TestCase testCase)
            return;

        if (_viewModel.EditCaseCommand.CanExecute(testCase))
            _viewModel.EditCaseCommand.Execute(testCase);
    }
}

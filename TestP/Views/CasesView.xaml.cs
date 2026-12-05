using System.Windows.Controls;
using System.Windows.Input;
using TestP.Models;
using TestP.ViewModels;

namespace TestP.Views;

public partial class CasesView : UserControl
{
    private readonly CasesViewModel _viewModel;

    public CasesView(CasesViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        DataContext = viewModel;
    }

    private void CasesGrid_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (CasesGrid.SelectedItem is not TestCase testCase)
            return;

        if (_viewModel.EditCaseCommand.CanExecute(testCase))
            _viewModel.EditCaseCommand.Execute(testCase);
    }
}

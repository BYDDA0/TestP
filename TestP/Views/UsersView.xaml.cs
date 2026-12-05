using System.Windows.Controls;
using System.Windows.Input;
using TestP.Models;
using TestP.ViewModels;

namespace TestP.Views;

public partial class UsersView : UserControl
{
    private readonly UsersViewModel _viewModel;

    public UsersView(UsersViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        DataContext = viewModel;

        if (!viewModel.CanManageUsers)
        {
            NewUserButton.Visibility = System.Windows.Visibility.Collapsed;
            ActionsColumn.Visibility = System.Windows.Visibility.Collapsed;
        }
    }

    private void UsersGrid_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (!_viewModel.CanManageUsers)
            return;

        if (UsersGrid.SelectedItem is not TestUser user)
            return;

        if (_viewModel.EditUserCommand.CanExecute(user))
            _viewModel.EditUserCommand.Execute(user);
    }
}

using System.Windows.Controls;
using TestP.ViewModels;

namespace TestP.Views;

public partial class ProfileView : UserControl
{
    public ProfileView(ProfileViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;
    }
}

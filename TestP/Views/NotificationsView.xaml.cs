using System.Windows.Controls;
using TestP.ViewModels;

namespace TestP.Views;

public partial class NotificationsView : UserControl
{
    public NotificationsView(NotificationsViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;
    }
}

using System.Windows;
using System.Windows.Controls;
using TestP.ViewModels;

namespace TestP.Views;

public partial class NotificationsView : UserControl
{
    public NotificationsView(NotificationsViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;

        // Колонка действий нужна только администратору.
        if (!AppState.Instance.IsAdmin && NotificationsGrid.Columns.Count > 3)
            NotificationsGrid.Columns[3].Visibility = Visibility.Collapsed;
    }
}

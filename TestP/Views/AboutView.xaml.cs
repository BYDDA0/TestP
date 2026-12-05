using System.Windows.Controls;
using TestP.ViewModels;

namespace TestP.Views;

public partial class AboutView : UserControl
{
    public AboutView(AboutViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;
    }
}

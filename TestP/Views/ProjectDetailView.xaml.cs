using System.Windows.Controls;
using TestP.ViewModels;

namespace TestP.Views;

public partial class ProjectDetailView : UserControl
{
    public ProjectDetailView(ProjectDetailViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;

        // Вкладки проекта используют те же разделы, что и основная навигация.
        SuitesHost.Content = new SuitesView(viewModel.Suites, embedded: true);
        PlansHost.Content = new PlansView(viewModel.Plans, embedded: true);
    }
}

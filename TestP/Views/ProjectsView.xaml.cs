using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using TestP.Models;
using TestP.ViewModels;

namespace TestP.Views;

public partial class ProjectsView : UserControl
{
    private readonly ProjectsViewModel _viewModel;

    public ProjectsView(ProjectsViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        DataContext = viewModel;
    }

    private void ProjectCard_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        // Клик по кнопке внутри карточки не должен открывать проект.
        if (FindAncestor<ButtonBase>(e.OriginalSource as DependencyObject) is not null)
            return;

        if (sender is FrameworkElement { DataContext: Project project })
            _viewModel.OpenOverviewCommand.Execute(project);
    }

    private static T? FindAncestor<T>(DependencyObject? current) where T : DependencyObject
    {
        while (current is not null)
        {
            if (current is T match)
                return match;
            current = VisualTreeHelper.GetParent(current);
        }

        return null;
    }
}

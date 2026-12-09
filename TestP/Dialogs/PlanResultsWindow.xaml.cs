using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using TestP.Data;
using TestP.Services;
using TestP.Models;

namespace TestP.Dialogs;

/// <summary>Список тестов плана и переход к вводу результата.</summary>
public partial class PlanResultsWindow : Window
{
    private readonly int _planId;
    private TestPlan? _plan;
    private List<PlanTestItem> _tests = new();

    public PlanResultsWindow(int planId)
    {
        InitializeComponent();
        _planId = planId;
        Loaded += OnLoaded;
    }

    private async void OnLoaded(object sender, RoutedEventArgs e) => await LoadAsync();

    private async Task LoadAsync()
    {
        try
        {
            var plans = await PlansRepository.GetAllAsync();
            _plan = plans.FirstOrDefault(p => p.Id == _planId);

            if (_plan is null)
            {
                MessageBox.Show(this, "Тест-план не найден — возможно, он был удалён.",
                    "Результаты", MessageBoxButton.OK, MessageBoxImage.Warning);
                Close();
                return;
            }

            PlanTitleText.Text = _plan.Name;
            PlanSubtitleText.Text = $"{_plan.ProjectName} · {_plan.Period}";
            ProgressBar.Value = _plan.ProgressPercent;
            ProgressText.Text = $"{_plan.ProgressPercent}%";
            CountsText.Text =
                $"Тестов: {_plan.TotalTests} · PASSED: {_plan.PassedTests} · FAILED: {_plan.FailedTests}";

            _tests = await TestsRepository.GetByPlanAsync(_planId);
            TestsGrid.ItemsSource = _tests;

            var empty = _tests.Count == 0;
            EmptyState.Visibility = empty ? Visibility.Visible : Visibility.Collapsed;
            TestsGrid.Visibility = empty ? Visibility.Collapsed : Visibility.Visible;
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Не удалось загрузить результаты",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void OpenSelected_Click(object sender, RoutedEventArgs e) => OpenSelected();

    private void TestsGrid_MouseDoubleClick(object sender, MouseButtonEventArgs e) => OpenSelected();

    private void OpenRow_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button { DataContext: PlanTestItem test })
        {
            TestsGrid.SelectedItem = test;
            OpenSelected();
        }
    }

    private void OpenSelected()
    {
        if (_plan is null || TestsGrid.SelectedItem is not PlanTestItem test)
            return;

        var window = new TestResultWindow(_plan, test) { Owner = this };
        WindowLayout.FitToWorkArea(window);
        window.ShowDialog();
        _ = LoadAsync();
    }

    private void Refresh_Click(object sender, RoutedEventArgs e) => _ = LoadAsync();

    private void Close_Click(object sender, RoutedEventArgs e) => Close();
}

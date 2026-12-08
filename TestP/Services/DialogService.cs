using System.Windows;
using TestP.Dialogs;
using TestP.Models;

namespace TestP.Services;

/// <summary>Открытие модальных форм создания/редактирования.</summary>
public static class DialogService
{
    private static Window? Owner =>
        Application.Current?.MainWindow is { IsLoaded: true } window ? window : null;

    public static bool ShowProjectEditor(Project? project)
    {
        var window = new ProjectEditorWindow(project);
        if (Owner is not null)
            window.Owner = Owner;
        return window.ShowDialog() == true;
    }

    public static bool ShowSuiteEditor(int projectId, TestSuite? suite, int? parentSuiteId = null)
    {
        var window = new TestSuiteEditorWindow(projectId, suite, parentSuiteId);
        if (Owner is not null)
            window.Owner = Owner;
        return window.ShowDialog() == true;
    }

    public static bool ShowCaseEditor(int? projectId, int? suiteId, TestCase? testCase)
    {
        var window = new TestCaseEditorWindow(projectId, suiteId, testCase);
        if (Owner is not null)
            window.Owner = Owner;
        return window.ShowDialog() == true;
    }

    public static bool ShowPlanEditor(int projectId, TestPlan? plan, out int? createdPlanId)
    {
        var window = new TestPlanEditorWindow(projectId, plan);
        if (Owner is not null)
            window.Owner = Owner;
        var saved = window.ShowDialog() == true;
        createdPlanId = saved ? window.CreatedPlanId : null;
        return saved;
    }

    public static void ShowPlanResults(int planId)
    {
        var window = new PlanResultsWindow(planId);
        if (Owner is not null)
            window.Owner = Owner;
        window.ShowDialog();
    }

    public static bool ShowUserEditor(TestUser? user)
    {
        var window = new UserEditorWindow(user);
        if (Owner is not null)
            window.Owner = Owner;
        return window.ShowDialog() == true;
    }

    public static bool ShowNotificationEditor()
    {
        var window = new NotificationEditorWindow();
        if (Owner is not null)
            window.Owner = Owner;
        return window.ShowDialog() == true;
    }
}

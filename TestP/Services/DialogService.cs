using System.Windows;
using TestP.Dialogs;
using TestP.Models;

namespace TestP.Services;

/// <summary>Открытие модальных форм создания/редактирования.</summary>
public static class DialogService
{
    private static Window? Owner =>
        Application.Current?.MainWindow is { IsLoaded: true } window ? window : null;

    public static bool ShowProjectEditor(Project? project) =>
        ShowDialog(new ProjectEditorWindow(project));

    public static bool ShowSuiteEditor(int projectId, TestSuite? suite, int? parentSuiteId = null) =>
        ShowDialog(new TestSuiteEditorWindow(projectId, suite, parentSuiteId));

    public static bool ShowCaseEditor(int? projectId, int? suiteId, TestCase? testCase) =>
        ShowDialog(new TestCaseEditorWindow(projectId, suiteId, testCase));

    public static bool ShowPlanEditor(int projectId, TestPlan? plan, out int? createdPlanId)
    {
        var window = new TestPlanEditorWindow(projectId, plan);
        var saved = ShowDialog(window);
        createdPlanId = saved ? window.CreatedPlanId : null;
        return saved;
    }

    public static void ShowPlanResults(int planId) =>
        ShowDialog(new PlanResultsWindow(planId));

    public static bool ShowUserEditor(TestUser? user) =>
        ShowDialog(new UserEditorWindow(user));

    public static bool ShowNotificationEditor() =>
        ShowDialog(new NotificationEditorWindow());

    public static bool ShowProjectMemberEditor(int projectId, IReadOnlyList<TestUser> users) =>
        ShowDialog(new ProjectMemberEditorWindow(projectId, users));

    public static bool ShowIntegrationEditor(int projectId, Integration? integration) =>
        ShowDialog(new IntegrationEditorWindow(projectId, integration));

    private static bool ShowDialog(Window window)
    {
        if (Owner is not null)
            window.Owner = Owner;

        WindowLayout.FitToWorkArea(window);
        return window.ShowDialog() == true;
    }
}

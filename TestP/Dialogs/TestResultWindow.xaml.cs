using System.ComponentModel;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using TestP.Data;
using TestP.Models;
using TestP.Services;
using TestP.ViewModels;

namespace TestP.Dialogs;

/// <summary>Ввод результата теста: статус, ответственный, комментарий и статусы шагов.</summary>
public partial class TestResultWindow : Window
{
    private readonly TestPlan _plan;
    private readonly PlanTestItem _test;
    private readonly List<ResultStepItem> _steps = new();
    private List<TestStatus> _statuses = new();

    public TestResultWindow(TestPlan plan, PlanTestItem test)
    {
        InitializeComponent();
        _plan = plan;
        _test = test;
        Loaded += OnLoaded;
    }

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        try
        {
            _statuses = AppState.Instance.Statuses.Count > 0
                ? AppState.Instance.Statuses
                : await StatusesRepository.GetAllAsync();

            var users = await UsersRepository.GetAllAsync();
            var runs = await TestRunsRepository.GetByPlanAsync(_plan.Id);

            TestTitleText.Text = _test.CaseTitle;
            TestMetaText.Text = $"{_plan.Name} · {_test.RunName}";
            HeaderMetaText.Text = $"{_plan.Name} · {_test.RunName}";
            DescriptionText.Text = string.IsNullOrWhiteSpace(_test.CaseDescription)
                ? "Описание не задано."
                : _test.CaseDescription!;
            PreconditionsText.Text = string.IsNullOrWhiteSpace(_test.Preconditions)
                ? "— не заданы —"
                : _test.Preconditions!;
            TeardownText.Text = string.IsNullOrWhiteSpace(_test.Postconditions)
                ? "— не задан —"
                : _test.Postconditions!;

            AssignedCombo.ItemsSource = users.Where(u => u.IsActive).ToList();
            AssignedCombo.SelectedValue = _test.AssignedToUserId ?? AppState.Instance.CurrentUser?.Id;

            RunCombo.ItemsSource = runs;
            RunCombo.SelectedValue = _test.TestRunId;

            StatusCombo.ItemsSource = _statuses;
            StatusCombo.SelectedValue = _test.StatusId;

            ApplyStatusCombo.ItemsSource = _statuses;
            ApplyStatusCombo.SelectedValue = _test.StatusId;

            CommentEditor.Text = _test.Comment ?? string.Empty;

            await LoadStepsAsync();

            AttachmentsControl.Configure("Test", _test.TestId, "Вложения к результату");
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Не удалось загрузить результат",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private async Task LoadStepsAsync()
    {
        var definitions = await StepsRepository.GetByCaseAsync(_test.TestCaseId);

        _steps.Clear();

        if (definitions.Count > 0)
        {
            foreach (var step in definitions)
            {
                _steps.Add(new ResultStepItem(
                    _steps.Count + 1,
                    string.IsNullOrWhiteSpace(step.Title) ? $"Шаг {_steps.Count + 1}" : step.Title!,
                    step.Scenario,
                    step.ExpectedResult,
                    step.AttachmentName,
                    step.AttachmentPath,
                    _statuses,
                    _test.StatusId));
            }
        }
        else if (!string.IsNullOrWhiteSpace(_test.Steps) || !string.IsNullOrWhiteSpace(_test.ExpectedResult))
        {
            _steps.Add(new ResultStepItem(1, "Шаг 1", _test.Steps, _test.ExpectedResult,
                null, null, _statuses, _test.StatusId));
        }

        var savedJson = await TestResultsRepository.GetLatestStepResultsAsync(_test.TestId);
        if (!string.IsNullOrWhiteSpace(savedJson))
            ApplySavedStepResults(savedJson);

        StepsList.ItemsSource = null;
        StepsList.ItemsSource = _steps;

        foreach (var step in _steps)
            step.PropertyChanged += Step_PropertyChanged;

        var hasSteps = _steps.Count > 0;
        NoStepsText.Visibility = hasSteps ? Visibility.Collapsed : Visibility.Visible;
        ApplyStatusCombo.IsEnabled = hasSteps;

        RecalculateOverallStatus();
    }

    private void Step_PropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(ResultStepItem.StatusId))
            RecalculateOverallStatus();
    }

    /// <summary>
    /// Итоговый статус выводится из шагов: все шаги с одним статусом — он же,
    /// разные статусы — FAILED (кейс не пройден, если хотя бы один шаг не пройден).
    /// </summary>
    private void RecalculateOverallStatus()
    {
        if (_steps.Count == 0 || _statuses.Count == 0)
            return;

        var distinct = _steps.Select(step => step.StatusId).Distinct().ToList();
        var targetId = distinct.Count == 1
            ? distinct[0]
            : _statuses.FirstOrDefault(s =>
                string.Equals(s.Name, "FAILED", StringComparison.OrdinalIgnoreCase))?.Id ?? distinct[0];

        if (StatusCombo.SelectedValue is not int current || current != targetId)
            StatusCombo.SelectedValue = targetId;
    }

    private void ApplySavedStepResults(string json)
    {
        try
        {
            var saved = JsonSerializer.Deserialize<List<StepResultDto>>(json);
            if (saved is null)
                return;

            for (var i = 0; i < _steps.Count && i < saved.Count; i++)
            {
                var statusName = saved[i].Status;
                var status = _statuses.FirstOrDefault(s =>
                    string.Equals(s.Name, statusName, StringComparison.OrdinalIgnoreCase));
                if (status is not null)
                    _steps[i].StatusId = status.Id;
            }
        }
        catch (JsonException)
        {
            // Старый или повреждённый JSON не должен блокировать окно результата.
        }
    }

    private void ApplyToSteps_Click(object sender, RoutedEventArgs e)
    {
        if (ApplyStatusCombo.SelectedValue is not int statusId)
            return;

        foreach (var step in _steps)
            step.StatusId = statusId;
    }

    private async void Save_Click(object sender, RoutedEventArgs e)
    {
        RecalculateOverallStatus();

        if (StatusCombo.SelectedValue is not int statusId)
        {
            MessageBox.Show(this, "Выберите статус теста.", "Проверка",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (_steps.Any(step => step.StatusId <= 0))
        {
            MessageBox.Show(this, "Укажите статус для каждого шага.", "Проверка",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var stepResults = _steps
            .Select(step => new StepResultDto(
                step.Title,
                _statuses.FirstOrDefault(s => s.Id == step.StatusId)?.Name))
            .ToList();

        var json = stepResults.Count > 0 ? JsonSerializer.Serialize(stepResults) : null;
        var assignedTo = AssignedCombo.SelectedValue as int?;

        try
        {
            await TestResultsRepository.SaveAsync(
                _test.TestId,
                statusId,
                EmptyToNull(CommentEditor.Text),
                json,
                AppState.Instance.CurrentUser?.Id,
                assignedTo);

            await AttachmentsControl.PersistAsync(_test.TestId);

            DialogResult = true;
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Ошибка сохранения результата",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void OpenStepAttachment_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement { DataContext: ResultStepItem item })
            return;

        if (string.IsNullOrWhiteSpace(item.AttachmentPath))
            return;

        try
        {
            AttachmentStorage.Open(item.AttachmentPath);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Не удалось открыть вложение шага",
                MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private static string? EmptyToNull(string text) =>
        string.IsNullOrWhiteSpace(text) ? null : text.Trim();

    private void Cancel_Click(object sender, RoutedEventArgs e) => Close();
}

public sealed record StepResultDto(string? Title, string? Status);

public sealed class ResultStepItem : INotifyPropertyChanged
{
    private int _statusId;

    public ResultStepItem(
        int number,
        string title,
        string? scenario,
        string? expectedResult,
        string? attachmentName,
        string? attachmentPath,
        IEnumerable<TestStatus> statuses,
        int statusId)
    {
        Number = number;
        Title = title;
        Scenario = string.IsNullOrWhiteSpace(scenario) ? "—" : scenario;
        ExpectedResult = string.IsNullOrWhiteSpace(expectedResult) ? "—" : expectedResult;
        AttachmentName = string.IsNullOrWhiteSpace(attachmentName) ? null : attachmentName;
        AttachmentPath = string.IsNullOrWhiteSpace(attachmentPath) ? null : attachmentPath;
        Statuses = statuses.ToList();
        _statusId = statusId;
    }

    public int Number { get; }
    public string Title { get; }
    public string Scenario { get; }
    public string ExpectedResult { get; }
    public string? AttachmentName { get; }
    public string? AttachmentPath { get; }
    public List<TestStatus> Statuses { get; }

    public bool HasAttachment =>
        !string.IsNullOrWhiteSpace(AttachmentPath) ||
        !string.IsNullOrWhiteSpace(AttachmentName);

    public string AttachmentDisplay =>
        HasAttachment ? $"📎 {AttachmentName ?? "Вложение"}" : string.Empty;

    public int StatusId
    {
        get => _statusId;
        set
        {
            if (_statusId == value)
                return;

            _statusId = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(StatusId)));
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;
}

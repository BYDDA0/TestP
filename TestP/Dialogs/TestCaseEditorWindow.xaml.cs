using System.Windows;
using System.Windows.Controls;
using TestP.Controls;
using TestP.Data;
using TestP.Models;
using TestP.Services;
using TestP.ViewModels;

namespace TestP.Dialogs;

public partial class TestCaseEditorWindow : Window
{
    private readonly int? _projectId;
    private readonly int? _initialSuiteId;
    private TestCase? _editingCase;
    private List<TestSuite> _suites = new();
    private readonly List<StepEditorCard> _stepCards = new();
    private bool _suppressStepsToggle;

    public TestCaseEditorWindow(int? projectId, int? suiteId, TestCase? existing)
    {
        InitializeComponent();
        _projectId = projectId;
        _initialSuiteId = suiteId;
        _editingCase = existing;
        Loaded += OnLoaded;
    }

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        try
        {
            _suites = await SuitesRepository.GetAllAsync(_projectId);
            SuiteCombo.ItemsSource = _suites;

            var steps = _editingCase is null
                ? new List<TestCaseStep>()
                : await StepsRepository.GetByCaseAsync(_editingCase.Id);

            LoadCase(_editingCase, steps);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Не удалось загрузить данные",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void LoadCase(TestCase? testCase, List<TestCaseStep> steps)
    {
        _editingCase = testCase;
        var isEdit = testCase is not null;
        var hasSteps = steps.Count > 0;

        TitleText.Text = isEdit ? "Редактировать Тест Кейс" : "Создать Тест Кейс";
        SaveButton.Content = isEdit ? "СОХРАНИТЬ" : "СОЗДАТЬ";

        NameBox.Text = testCase?.Title ?? string.Empty;
        PreconditionsEditor.Text = testCase?.Preconditions ?? string.Empty;
        ScenarioEditor.Text = hasSteps ? string.Empty : testCase?.Steps ?? string.Empty;
        ExpectedResultEditor.Text = hasSteps ? string.Empty : testCase?.ExpectedResult ?? string.Empty;
        PostconditionsEditor.Text = testCase?.Postconditions ?? string.Empty;
        DescriptionEditor.Text = testCase?.Description ?? string.Empty;
        EstimateBox.Text = testCase?.Estimate ?? string.Empty;

        SuiteCombo.SelectedValue = testCase?.SuiteId ?? _initialSuiteId ?? _suites.FirstOrDefault()?.Id;

        ClearStepCards();
        foreach (var step in steps)
            AddStepCard(step);

        _suppressStepsToggle = true;
        StepsToggle.IsChecked = hasSteps;
        _suppressStepsToggle = false;
        ApplyStepsMode(hasSteps);

        SaveButton.IsEnabled = !string.IsNullOrWhiteSpace(NameBox.Text);
        AttachmentsControl.Configure("TestCase", testCase?.Id, "Вложения к тест-кейсу");
    }

    private void ApplyStepsMode(bool enabled)
    {
        ScenarioLabel.Text = enabled ? "Шаги" : "Сценарий";
        ScenarioPanel.Visibility = enabled ? Visibility.Collapsed : Visibility.Visible;
        StepsPanel.Visibility = enabled ? Visibility.Visible : Visibility.Collapsed;
    }

    private void StepsToggle_Changed(object sender, RoutedEventArgs e)
    {
        if (_suppressStepsToggle)
            return;

        var enabled = StepsToggle.IsChecked == true;

        if (enabled && _stepCards.Count == 0)
        {
            AddStepCard(new TestCaseStep
            {
                Scenario = ScenarioEditor.Text,
                ExpectedResult = ExpectedResultEditor.Text
            });
        }

        ApplyStepsMode(enabled);
    }

    private void AddStep_Click(object sender, RoutedEventArgs e) => AddStepCard(null);

    private void AddStepCard(TestCaseStep? step)
    {
        var card = new StepEditorCard();
        if (step is not null)
        {
            card.Title = step.Title ?? string.Empty;
            card.Scenario = step.Scenario ?? string.Empty;
            card.ExpectedResult = step.ExpectedResult ?? string.Empty;
            card.SetAttachment(step.AttachmentName, step.AttachmentPath);
        }

        card.RemoveRequested += (_, _) => RemoveStepCard(card);
        _stepCards.Add(card);
        StepsHost.Children.Add(card);
        RenumberSteps();
    }

    private void RemoveStepCard(StepEditorCard card)
    {
        if (!_stepCards.Remove(card))
            return;

        StepsHost.Children.Remove(card);
        RenumberSteps();
    }

    private void RenumberSteps()
    {
        for (var i = 0; i < _stepCards.Count; i++)
            _stepCards[i].SetNumber(i + 1);
    }

    private void ClearStepCards()
    {
        _stepCards.Clear();
        StepsHost.Children.Clear();
    }

    private void Required_Changed(object sender, TextChangedEventArgs e) =>
        SaveButton.IsEnabled = !string.IsNullOrWhiteSpace(NameBox.Text);

    private async void Save_Click(object sender, RoutedEventArgs e)
    {
        var title = NameBox.Text.Trim();

        if (title.Length == 0)
        {
            MessageBox.Show(this, "Укажите имя тест-кейса.", "Проверка",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (SuiteCombo.SelectedValue is not int suiteId)
        {
            MessageBox.Show(this, "Выберите тестовый набор.", "Проверка",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var stepsMode = StepsToggle.IsChecked == true;
        var steps = new List<TestCaseStep>();
        var stepCardsUsed = new List<StepEditorCard>();
        string? scenario;
        string? expected;

        if (stepsMode)
        {
            foreach (var card in _stepCards)
            {
                if (!card.IsFilled)
                    continue;

                var stepScenario = card.Scenario.Trim();
                var stepExpected = card.ExpectedResult.Trim();

                if (stepScenario.Length == 0 || stepExpected.Length == 0)
                {
                    MessageBox.Show(this,
                        $"Заполните сценарий и ожидаемый результат для шага {steps.Count + 1}.",
                        "Проверка", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                steps.Add(new TestCaseStep
                {
                    Title = string.IsNullOrWhiteSpace(card.Title)
                        ? $"Шаг {steps.Count + 1}"
                        : card.Title.Trim(),
                    Scenario = stepScenario,
                    ExpectedResult = stepExpected,
                    AttachmentName = card.AttachmentName,
                    AttachmentPath = card.AttachmentPath
                });
                stepCardsUsed.Add(card);
            }

            if (steps.Count == 0)
            {
                MessageBox.Show(this, "Добавьте хотя бы один шаг или выключите режим «Шаги».",
                    "Проверка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            scenario = BuildStepsSummary(steps);
            expected = null;
        }
        else
        {
            scenario = ScenarioEditor.Text.Trim();
            expected = ExpectedResultEditor.Text.Trim();

            if (scenario.Length == 0 || expected.Length == 0)
            {
                MessageBox.Show(this, "Заполните обязательные поля: Сценарий и Ожидаемый результат.",
                    "Проверка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
        }

        try
        {
            int caseId;

            if (_editingCase is null)
            {
                caseId = await CasesRepository.InsertAsync(
                    suiteId,
                    title,
                    EmptyToNull(DescriptionEditor.Text),
                    EmptyToNull(PreconditionsEditor.Text),
                    EmptyToNull(scenario),
                    EmptyToNull(expected),
                    EmptyToNull(PostconditionsEditor.Text),
                    EmptyToNull(EstimateBox.Text),
                    "Medium",
                    Array.Empty<int>(),
                    AppState.Instance.CurrentUser?.Id);
            }
            else
            {
                caseId = _editingCase.Id;
                await CasesRepository.UpdateAsync(
                    caseId,
                    suiteId,
                    title,
                    EmptyToNull(DescriptionEditor.Text),
                    EmptyToNull(PreconditionsEditor.Text),
                    EmptyToNull(scenario),
                    EmptyToNull(expected),
                    EmptyToNull(PostconditionsEditor.Text),
                    EmptyToNull(EstimateBox.Text),
                    _editingCase.Priority,
                    Array.Empty<int>());
            }

            var oldStepAttachments = _editingCase is null
                ? new List<string>()
                : (await StepsRepository.GetByCaseAsync(caseId))
                    .Select(s => s.AttachmentPath)
                    .Where(p => !string.IsNullOrWhiteSpace(p))
                    .Select(p => p!)
                    .ToList();

            if (stepsMode)
            {
                for (var i = 0; i < steps.Count; i++)
                {
                    var card = stepCardsUsed[i];
                    if (card.PendingAttachmentSource is not string source)
                        continue;

                    var stored = AttachmentStorage.CopyToStorage("TestCaseStep", caseId, source);
                    steps[i].AttachmentName = stored.FileName;
                    steps[i].AttachmentPath = stored.RelativePath;
                }
            }

            await StepsRepository.ReplaceAsync(caseId, stepsMode ? steps : Array.Empty<TestCaseStep>());

            var newStepPaths = stepsMode
                ? steps
                    .Select(s => s.AttachmentPath)
                    .Where(p => !string.IsNullOrWhiteSpace(p))
                    .Select(p => p!)
                    .ToHashSet(StringComparer.OrdinalIgnoreCase)
                : new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (var oldPath in oldStepAttachments)
            {
                if (!newStepPaths.Contains(oldPath))
                    AttachmentStorage.Delete(oldPath);
            }

            await AttachmentsControl.PersistAsync(caseId);

            DialogResult = true;
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Ошибка сохранения",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private static string BuildStepsSummary(IReadOnlyList<TestCaseStep> steps) =>
        string.Join("\n", steps.Select((step, index) => $"{index + 1}. {step.Title}"));

    private static string? EmptyToNull(string? text) =>
        string.IsNullOrWhiteSpace(text) ? null : text.Trim();

    private void Back_Click(object sender, RoutedEventArgs e) => Close();

    private void Cancel_Click(object sender, RoutedEventArgs e) => Close();
}

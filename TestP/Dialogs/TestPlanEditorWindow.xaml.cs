using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;
using TestP.Data;
using TestP.Models;
using TestP.ViewModels;

namespace TestP.Dialogs;

public partial class TestPlanEditorWindow : Window
{
    private readonly int _projectId;
    private List<TestPlan> _plans = new();
    private List<TestSuite> _suites = new();
    private List<TestCase> _cases = new();
    private readonly HashSet<int> _selectedIds = new();
    private TestPlan? _editingPlan;
    private bool _suppressPlanSelection;

    public TestPlanEditorWindow(int projectId, TestPlan? existing)
    {
        InitializeComponent();
        _projectId = projectId;
        _editingPlan = existing;
        Loaded += OnLoaded;
    }

    /// <summary>Идентификатор созданного плана (null при редактировании).</summary>
    public int? CreatedPlanId { get; private set; }

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        try
        {
            ProjectNameText.Text = AppState.Instance.Projects
                .FirstOrDefault(p => p.Id == _projectId)?.Name ?? "Проект";

            _suites = await SuitesRepository.GetAllAsync(_projectId);
            var allCases = await CasesRepository.GetAllAsync(null);
            _cases = allCases.Where(c => c.ProjectId == _projectId).ToList();
            _plans = await PlansRepository.GetAllAsync(_projectId);

            ApplyPlanFilter();

            if (_editingPlan is not null)
            {
                _selectedIds.Clear();
                foreach (var id in await PlansRepository.GetCaseIdsAsync(_editingPlan.Id))
                    _selectedIds.Add(id);
            }

            await LoadPlanAsync(_editingPlan);

            if (_editingPlan is not null)
            {
                _suppressPlanSelection = true;
                PlansList.SelectedItem = _plans.FirstOrDefault(p => p.Id == _editingPlan.Id);
                _suppressPlanSelection = false;
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Не удалось загрузить данные",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void ApplyPlanFilter()
    {
        var query = PlanSearchBox.Text.Trim();
        var filtered = _plans
            .Where(p => query.Length == 0 || p.Name.Contains(query, StringComparison.OrdinalIgnoreCase))
            .ToList();
        PlansList.ItemsSource = filtered;
    }

    private void PlanSearch_TextChanged(object sender, TextChangedEventArgs e) => ApplyPlanFilter();

    private async void PlansList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_suppressPlanSelection)
            return;

        if (PlansList.SelectedItem is not TestPlan plan)
            return;

        _selectedIds.Clear();
        foreach (var id in await PlansRepository.GetCaseIdsAsync(plan.Id))
            _selectedIds.Add(id);

        await LoadPlanAsync(plan);
    }

    private async Task LoadPlanAsync(TestPlan? plan)
    {
        _editingPlan = plan;
        var isEdit = plan is not null;

        TitleText.Text = isEdit ? "Редактировать Тест План" : "Создать Тест План";
        SaveButton.Content = isEdit ? "СОХРАНИТЬ" : "СОЗДАТЬ";

        NameBox.Text = plan?.Name ?? string.Empty;
        DescriptionEditor.Text = plan?.Description ?? string.Empty;
        StartDatePicker.SelectedDate = plan?.StartDate ?? DateTime.Today;
        EndDatePicker.SelectedDate = plan?.EndDate ?? DateTime.Today.AddDays(1);

        var parentOptions = new List<PlanOption> { new(0, "— нет —") };
        parentOptions.AddRange(_plans
            .Where(p => plan is null || p.Id != plan.Id)
            .Select(p => new PlanOption(p.Id, p.Name)));
        ParentPlanCombo.ItemsSource = parentOptions;
        ParentPlanCombo.SelectedValue = plan?.ParentPlanId ?? 0;

        BuildCasesTree();
        SaveButton.IsEnabled = !string.IsNullOrWhiteSpace(NameBox.Text);
        AttachmentsControl.Configure("TestPlan", plan?.Id, "Вложения к тест-плану");
        await Task.CompletedTask;
    }

    private void BuildCasesTree()
    {
        if (!IsLoaded)
            return;

        var query = CaseSearchBox.Text.Trim();
        var showArchived = ShowArchivedToggle.IsChecked == true;

        bool Matches(TestCase testCase)
        {
            if (!showArchived && testCase.IsArchived)
                return false;

            return query.Length == 0 ||
                   testCase.Title.Contains(query, StringComparison.OrdinalIgnoreCase);
        }

        var filtered = _cases.Where(Matches).ToList();
        var nodes = new List<PlanSuiteNode>();

        foreach (var suite in _suites)
        {
            var suiteCases = filtered
                .Where(c => c.SuiteId == suite.Id)
                .OrderBy(c => c.Title)
                .Select(c => new PlanCaseNode(c.Id, c.Title, _selectedIds.Contains(c.Id)))
                .ToList();

            if (suiteCases.Count == 0)
                continue;

            foreach (var caseNode in suiteCases)
            {
                caseNode.PropertyChanged += (_, args) =>
                {
                    if (args.PropertyName != nameof(PlanCaseNode.IsSelected))
                        return;
                    if (caseNode.IsSelected)
                        _selectedIds.Add(caseNode.CaseId);
                    else
                        _selectedIds.Remove(caseNode.CaseId);
                    UpdateSelectedCount();
                };
            }

            nodes.Add(new PlanSuiteNode(suite.Name, suiteCases));
        }

        CasesTree.ItemsSource = nodes;
        UpdateSelectedCount();
    }

    private void UpdateSelectedCount() =>
        SelectedCountText.Text = $"Выбрано: {_selectedIds.Count}";

    private void CaseSearch_TextChanged(object sender, TextChangedEventArgs e) => BuildCasesTree();

    private void CaseFilter_Changed(object sender, RoutedEventArgs e) => BuildCasesTree();

    private void Required_Changed(object sender, TextChangedEventArgs e) =>
        SaveButton.IsEnabled = !string.IsNullOrWhiteSpace(NameBox.Text);

    private void Dates_Changed(object sender, SelectionChangedEventArgs e) { }

    private async void Save_Click(object sender, RoutedEventArgs e)
    {
        var name = NameBox.Text.Trim();
        if (name.Length == 0)
        {
            MessageBox.Show(this, "Укажите имя тест-плана.", "Проверка",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var start = StartDatePicker.SelectedDate?.Date;
        var end = EndDatePicker.SelectedDate?.Date;

        if (start is null || end is null)
        {
            MessageBox.Show(this, "Укажите даты начала и завершения.", "Проверка",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (end < start)
        {
            MessageBox.Show(this, "Ожидаемая дата завершения не может быть раньше даты начала.",
                "Проверка", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var parentId = ParentPlanCombo.SelectedValue is int id && id > 0 ? id : (int?)null;

        if (_editingPlan is not null && parentId.HasValue && CreatesCycle(_editingPlan.Id, parentId.Value))
        {
            MessageBox.Show(this, "Нельзя выбрать вложенный план в качестве родительского.",
                "Проверка", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        try
        {
            if (_editingPlan is null)
            {
                CreatedPlanId = await PlansRepository.InsertAsync(
                    _projectId,
                    name,
                    EmptyToNull(DescriptionEditor.Text),
                    parentId,
                    null,
                    start,
                    end,
                    _selectedIds.ToList(),
                    AppState.Instance.CurrentUser?.Id);
            }
            else
            {
                await PlansRepository.UpdateAsync(
                    _editingPlan.Id,
                    name,
                    EmptyToNull(DescriptionEditor.Text),
                    parentId,
                    null,
                    start,
                    end,
                    _selectedIds.ToList(),
                    AppState.Instance.CurrentUser?.Id);
            }

            var planId = _editingPlan?.Id ?? CreatedPlanId;
            if (planId is int savedPlanId)
                await AttachmentsControl.PersistAsync(savedPlanId);

            DialogResult = true;
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Ошибка сохранения",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private bool CreatesCycle(int planId, int parentId)
    {
        var current = _plans.FirstOrDefault(p => p.Id == parentId);
        var guard = 0;
        while (current is not null && guard++ < 100)
        {
            if (current.Id == planId)
                return true;
            current = current.ParentPlanId is int next
                ? _plans.FirstOrDefault(p => p.Id == next)
                : null;
        }
        return false;
    }

    private static string? EmptyToNull(string text) =>
        string.IsNullOrWhiteSpace(text) ? null : text.Trim();

    private void New_Click(object sender, RoutedEventArgs e)
    {
        _suppressPlanSelection = true;
        PlansList.SelectedItem = null;
        _suppressPlanSelection = false;
        _selectedIds.Clear();
        _ = LoadPlanAsync(null);
    }

    private void Back_Click(object sender, RoutedEventArgs e) => Close();

    private void Cancel_Click(object sender, RoutedEventArgs e) => Close();
}

public sealed record PlanOption(int Id, string Name);

public sealed class PlanCaseNode : INotifyPropertyChanged
{
    private bool _isSelected;

    public PlanCaseNode(int caseId, string title, bool isSelected)
    {
        CaseId = caseId;
        Title = title;
        _isSelected = isSelected;
    }

    public int CaseId { get; }
    public string Title { get; }

    public bool IsSelected
    {
        get => _isSelected;
        set
        {
            if (_isSelected == value)
                return;
            _isSelected = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsSelected)));
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;
}

public sealed class PlanSuiteNode : INotifyPropertyChanged
{
    private bool? _isSelected;

    public PlanSuiteNode(string name, List<PlanCaseNode> cases)
    {
        Name = name;
        Cases = cases;
        foreach (var caseNode in cases)
            caseNode.PropertyChanged += ChildChanged;
        Recalculate();
    }

    public string Name { get; }
    public List<PlanCaseNode> Cases { get; }

    public bool? IsSelected
    {
        get => _isSelected;
        set
        {
            if (value is null)
                return;

            foreach (var caseNode in Cases)
                caseNode.IsSelected = value.Value;
            SetField(value.Value);
        }
    }

    private void ChildChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(PlanCaseNode.IsSelected))
            Recalculate();
    }

    private void Recalculate()
    {
        var selected = Cases.Count(c => c.IsSelected);
        var value = selected == 0 ? false : selected == Cases.Count ? true : (bool?)null;
        SetField(value);
    }

    private void SetField(bool? value)
    {
        if (_isSelected == value)
            return;
        _isSelected = value;
        OnPropertyChanged(nameof(IsSelected));
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    private void OnPropertyChanged([CallerMemberName] string? name = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}

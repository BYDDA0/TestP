using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using TestP.Data;
using TestP.Models;
using TestP.ViewModels;

namespace TestP.Dialogs;

public partial class TestSuiteEditorWindow : Window
{
    private readonly int _projectId;
    private readonly int? _initialParentId;
    private List<TestSuite> _allSuites = new();
    private TestSuite? _editingSuite;

    public TestSuiteEditorWindow(int projectId, TestSuite? existing, int? parentSuiteId = null)
    {
        InitializeComponent();
        _projectId = projectId;
        _editingSuite = existing;
        _initialParentId = parentSuiteId;
        Loaded += OnLoaded;
    }

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        try
        {
            ProjectNameText.Text = AppState.Instance.Projects
                .FirstOrDefault(p => p.Id == _projectId)?.Name ?? "Проект";

            _allSuites = await SuitesRepository.GetAllAsync(_projectId);
            BuildTree(SearchBox.Text);
            LoadSuite(_editingSuite);

            if (_editingSuite is null && _initialParentId is int parentId)
                ParentCombo.SelectedValue = parentId;
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Не удалось загрузить наборы",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void LoadSuite(TestSuite? suite)
    {
        _editingSuite = suite;
        var isEdit = suite is not null;

        TitleText.Text = isEdit ? "Редактировать Тестовый Набор" : "Создать Тестовый Набор";
        SaveButton.Content = isEdit ? "СОХРАНИТЬ" : "СОЗДАТЬ";
        NameBox.Text = suite?.Name ?? string.Empty;
        DescriptionEditor.Text = suite?.Description ?? string.Empty;

        var options = new List<SuiteOption> { new(0, "— нет —") };
        options.AddRange(_allSuites
            .Where(s => suite is null || s.Id != suite.Id)
            .Select(s => new SuiteOption(s.Id, s.Name)));

        ParentCombo.ItemsSource = options;
        ParentCombo.SelectedValue = suite?.ParentSuiteId ?? 0;
        SaveButton.IsEnabled = !string.IsNullOrWhiteSpace(NameBox.Text);
        AttachmentsControl.Configure("TestSuite", suite?.Id, "Вложения к тестовому набору");
        AttributesControl.Configure("TestSuite", suite?.Id);
    }

    private void BuildTree(string? query)
    {
        var text = (query ?? string.Empty).Trim();

        if (text.Length > 0)
        {
            var matches = _allSuites
                .Where(s => s.Name.Contains(text, StringComparison.OrdinalIgnoreCase))
                .Select(s => new SuiteNode(s))
                .ToList();
            SuitesTree.ItemsSource = matches;
            return;
        }

        var nodes = _allSuites.ToDictionary(s => s.Id, s => new SuiteNode(s));
        var roots = new List<SuiteNode>();

        foreach (var suite in _allSuites)
        {
            var node = nodes[suite.Id];
            if (suite.ParentSuiteId is int parentId && nodes.TryGetValue(parentId, out var parent))
                parent.Children.Add(node);
            else
                roots.Add(node);
        }

        SuitesTree.ItemsSource = roots;
    }

    private void SearchBox_TextChanged(object sender, TextChangedEventArgs e) => BuildTree(SearchBox.Text);

    private void SuitesTree_SelectedItemChanged(object sender, RoutedPropertyChangedEventArgs<object> e)
    {
        if (e.NewValue is SuiteNode node)
            LoadSuite(node.Suite);
    }

    private void New_Click(object sender, RoutedEventArgs e) => LoadSuite(null);

    private void Required_Changed(object sender, TextChangedEventArgs e) =>
        SaveButton.IsEnabled = !string.IsNullOrWhiteSpace(NameBox.Text);

    private async void Save_Click(object sender, RoutedEventArgs e)
    {
        var name = NameBox.Text.Trim();
        if (name.Length == 0)
        {
            MessageBox.Show(this, "Укажите имя тестового набора.", "Проверка",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var parentId = ParentCombo.SelectedValue is int id && id > 0 ? id : (int?)null;

        if (_editingSuite is not null && parentId.HasValue && CreatesCycle(_editingSuite.Id, parentId.Value))
        {
            MessageBox.Show(this, "Нельзя выбрать вложенный набор в качестве родительского.",
                "Проверка", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var attributeError = AttributesControl.Validate();
        if (attributeError is not null)
        {
            MessageBox.Show(this, attributeError, "Проверка",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        try
        {
            int suiteId;

            if (_editingSuite is null)
            {
                suiteId = await SuitesRepository.InsertAsync(
                    _projectId,
                    parentId,
                    name,
                    DescriptionEditor.Text,
                    AppState.Instance.CurrentUser?.Id);
            }
            else
            {
                suiteId = _editingSuite.Id;
                await SuitesRepository.UpdateAsync(
                    suiteId,
                    parentId,
                    name,
                    DescriptionEditor.Text);
            }

            await AttributesControl.PersistAsync(suiteId);
            await AttachmentsControl.PersistAsync(suiteId);

            DialogResult = true;
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Ошибка сохранения",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private bool CreatesCycle(int suiteId, int parentId)
    {
        var current = _allSuites.FirstOrDefault(s => s.Id == parentId);
        var guard = 0;
        while (current is not null && guard++ < 100)
        {
            if (current.Id == suiteId)
                return true;
            current = current.ParentSuiteId is int next
                ? _allSuites.FirstOrDefault(s => s.Id == next)
                : null;
        }
        return false;
    }

    private void Back_Click(object sender, RoutedEventArgs e) => Close();

    private void Cancel_Click(object sender, RoutedEventArgs e) => Close();
}

public sealed record SuiteOption(int Id, string Name);

public sealed class SuiteNode
{
    public SuiteNode(TestSuite suite)
    {
        Suite = suite;
    }

    public TestSuite Suite { get; }
    public string Name => Suite.Name;
    public int CaseCount => Suite.CaseCount;
    public ObservableCollection<SuiteNode> Children { get; } = new();
}

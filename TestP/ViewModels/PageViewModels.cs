using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Input;
using TestP.Data;
using TestP.Models;
using TestP.Services;

namespace TestP.ViewModels;

// -----------------------------------------------------------------------------
// Избранное / проекты
// -----------------------------------------------------------------------------
public sealed class ProjectsViewModel : ViewModelBase
{
    private readonly List<Project> _all = new();
    private string _searchText = string.Empty;
    private bool _showArchived;
    private bool _showFavoritesOnly;
    private string _statusText = string.Empty;

    public ProjectsViewModel()
    {
        RefreshCommand = new AsyncRelayCommand(_ => RefreshAsync());
        NewProjectCommand = new AsyncRelayCommand(_ => CreateProjectAsync());
        EditProjectCommand = new AsyncRelayCommand(parameter => EditProjectAsync(parameter as Project));
        DeleteProjectCommand = new AsyncRelayCommand(parameter => DeleteProjectAsync(parameter as Project));
        ToggleFavoriteCommand = new AsyncRelayCommand(parameter => ToggleFavoriteAsync(parameter as Project));
        OpenOverviewCommand = new RelayCommand(parameter => OpenProject(parameter as Project, "overview"));
        OpenSuitesCommand = new RelayCommand(parameter => OpenProject(parameter as Project, "suites"));
        OpenPlansCommand = new RelayCommand(parameter => OpenProject(parameter as Project, "plans"));
    }

    public ObservableCollection<Project> Projects { get; } = new();

    public string SearchText
    {
        get => _searchText;
        set { if (SetProperty(ref _searchText, value)) ApplyFilter(); }
    }

    public bool ShowArchived
    {
        get => _showArchived;
        set { if (SetProperty(ref _showArchived, value)) _ = RefreshAsync(); }
    }

    public bool ShowFavoritesOnly
    {
        get => _showFavoritesOnly;
        set { if (SetProperty(ref _showFavoritesOnly, value)) ApplyFilter(); }
    }

    public string StatusText
    {
        get => _statusText;
        set => SetProperty(ref _statusText, value);
    }

    public ICommand RefreshCommand { get; }
    public ICommand NewProjectCommand { get; }
    public ICommand EditProjectCommand { get; }
    public ICommand DeleteProjectCommand { get; }
    public ICommand ToggleFavoriteCommand { get; }
    public ICommand OpenOverviewCommand { get; }
    public ICommand OpenSuitesCommand { get; }
    public ICommand OpenPlansCommand { get; }

    public override async Task RefreshAsync()
    {
        try
        {
            var projects = await ProjectsRepository.GetAllAsync(
                ShowArchived,
                State.IsAdmin ? null : State.CurrentUser?.Id);
            _all.Clear();
            _all.AddRange(projects);
            ApplyFilter();
            State.Projects = projects;
            PopulateStatus();
        }
        catch (Exception ex)
        {
            StatusText = FormatError(ex);
        }
    }

    private async Task CreateProjectAsync()
    {
        if (!DialogService.ShowProjectEditor(null))
            return;

        await RefreshAsync();
        State.NotifyProjectsChanged();
    }

    private async Task EditProjectAsync(Project? project)
    {
        if (project is null)
            return;

        if (!DialogService.ShowProjectEditor(project))
            return;

        await RefreshAsync();
        State.NotifyProjectsChanged();
    }

    private async Task DeleteProjectAsync(Project? project)
    {
        if (project is null)
            return;

        var confirm = MessageBox.Show(
            $"Удалить проект «{project.Name}»?\n\nВместе с ним будут удалены все наборы, кейсы, планы и результаты тестов.",
            "Подтверждение удаления",
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning);

        if (confirm != MessageBoxResult.Yes)
            return;

        try
        {
            await ProjectsRepository.DeleteAsync(project.Id);
            if (State.SelectedProjectId == project.Id)
                State.SelectedProjectId = null;
            await RefreshAsync();
            State.NotifyProjectsChanged();
        }
        catch (Exception ex)
        {
            StatusText = $"Не удалось удалить: {FormatError(ex)}";
        }
    }

    private async Task ToggleFavoriteAsync(Project? project)
    {
        if (project is null)
            return;

        try
        {
            await ProjectsRepository.SetFavoriteAsync(project.Id, !project.IsFavorite);
            await RefreshAsync();
            State.NotifyProjectsChanged();
        }
        catch (Exception ex)
        {
            StatusText = FormatError(ex);
        }
    }

    private void OpenProject(Project? project, string tab)
    {
        if (project is null)
            return;

        State.ProjectDetailTab = tab;
        State.SelectedProjectId = project.Id;
        State.RequestNavigation("project");
    }

    private void ApplyFilter()
    {
        Projects.Clear();
        var query = _searchText.Trim();
        foreach (var project in _all)
        {
            if (query.Length > 0 &&
                !project.Name.Contains(query, StringComparison.OrdinalIgnoreCase) &&
                !(project.Description ?? string.Empty).Contains(query, StringComparison.OrdinalIgnoreCase))
                continue;
            if (_showFavoritesOnly && !project.IsFavorite)
                continue;
            Projects.Add(project);
        }

        PopulateStatus();
    }

    private void PopulateStatus() => StatusText = $"Проектов: {Projects.Count}";
}

// -----------------------------------------------------------------------------
// Тестовые наборы + кейсы в одном разделе (иерархия с наследованием)
// -----------------------------------------------------------------------------
public sealed class SuitesViewModel : ViewModelBase
{
    private readonly List<TestSuite> _allSuites = new();
    private readonly List<TestCase> _allCases = new();
    private string _suiteSearchText = string.Empty;
    private string _caseSearchText = string.Empty;
    private TestSuite? _selectedSuite;
    private bool _includeNested = true;
    private string _statusText = string.Empty;

    public SuitesViewModel()
    {
        RefreshCommand = new AsyncRelayCommand(_ => RefreshAsync());
        NewSuiteCommand = new AsyncRelayCommand(_ => CreateSuiteAsync(SelectedSuite));
        EditSuiteCommand = new AsyncRelayCommand(parameter => EditSuiteAsync(parameter as TestSuite ?? SelectedSuite));
        DeleteSuiteCommand = new AsyncRelayCommand(parameter => DeleteSuiteAsync(parameter as TestSuite ?? SelectedSuite));
        NewCaseCommand = new AsyncRelayCommand(_ => CreateCaseAsync());
        EditCaseCommand = new AsyncRelayCommand(parameter => EditCaseAsync(parameter as TestCase));
        DeleteCaseCommand = new AsyncRelayCommand(parameter => DeleteCaseAsync(parameter as TestCase));
    }

    public ObservableCollection<SuiteNode> SuiteTree { get; } = new();
    public ObservableCollection<TestCase> Cases { get; } = new();

    public string SuiteSearchText
    {
        get => _suiteSearchText;
        set { if (SetProperty(ref _suiteSearchText, value)) BuildTree(); }
    }

    public string CaseSearchText
    {
        get => _caseSearchText;
        set { if (SetProperty(ref _caseSearchText, value)) ApplyCaseFilter(); }
    }

    public bool IncludeNested
    {
        get => _includeNested;
        set { if (SetProperty(ref _includeNested, value)) ApplyCaseFilter(); }
    }

    public TestSuite? SelectedSuite
    {
        get => _selectedSuite;
        set
        {
            if (!SetProperty(ref _selectedSuite, value))
                return;
            OnPropertyChanged(nameof(SelectedSuiteTitle));
            ApplyCaseFilter();
        }
    }

    public string SelectedSuiteTitle => _selectedSuite is null
        ? "Выберите тестовый набор слева"
        : $"{_selectedSuite.Name} · кейсов: {Cases.Count}";

    public string StatusText
    {
        get => _statusText;
        set => SetProperty(ref _statusText, value);
    }

    public ICommand RefreshCommand { get; }
    public ICommand NewSuiteCommand { get; }
    public ICommand EditSuiteCommand { get; }
    public ICommand DeleteSuiteCommand { get; }
    public ICommand NewCaseCommand { get; }
    public ICommand EditCaseCommand { get; }
    public ICommand DeleteCaseCommand { get; }

    public void SelectNode(SuiteNode? node)
    {
        if (node is not null)
            SelectedSuite = node.Suite;
    }

    public override async Task RefreshAsync()
    {
        try
        {
            var previousId = _selectedSuite?.Id;
            var projectId = State.SelectedProjectId;

            var suites = await SuitesRepository.GetAllAsync(projectId);
            var allCases = await CasesRepository.GetAllAsync(null);

            var allowedProjects = State.IsAdmin ? null : State.VisibleProjectIds;
            if (allowedProjects is not null)
            {
                suites = suites.Where(s => allowedProjects.Contains(s.ProjectId)).ToList();
                allCases = allCases.Where(c => allowedProjects.Contains(c.ProjectId)).ToList();
            }

            _allSuites.Clear();
            _allSuites.AddRange(suites);
            _allCases.Clear();
            _allCases.AddRange(projectId.HasValue
                ? allCases.Where(c => c.ProjectId == projectId.Value)
                : allCases);

            BuildTree();

            var preferred = previousId.HasValue
                ? _allSuites.FirstOrDefault(s => s.Id == previousId.Value)
                : null;
            preferred ??= _allSuites.FirstOrDefault();

            _selectedSuite = preferred;
            OnPropertyChanged(nameof(SelectedSuite));
            OnPropertyChanged(nameof(SelectedSuiteTitle));
            ApplyCaseFilter();

            StatusText = $"Наборов: {_allSuites.Count} · Кейсов: {_allCases.Count}";
        }
        catch (Exception ex)
        {
            StatusText = FormatError(ex);
        }
    }

    private void BuildTree()
    {
        var query = _suiteSearchText.Trim();
        SuiteTree.Clear();

        if (query.Length > 0)
        {
            foreach (var suite in _allSuites
                         .Where(s => s.Name.Contains(query, StringComparison.OrdinalIgnoreCase))
                         .OrderBy(s => s.Name))
                SuiteTree.Add(new SuiteNode(suite));
            return;
        }

        var nodes = _allSuites.ToDictionary(s => s.Id, s => new SuiteNode(s));
        foreach (var suite in _allSuites.OrderBy(s => s.Name))
        {
            var node = nodes[suite.Id];
            if (suite.ParentSuiteId is int parentId && nodes.TryGetValue(parentId, out var parent))
                parent.Children.Add(node);
            else
                SuiteTree.Add(node);
        }
    }

    private async Task CreateSuiteAsync(TestSuite? parent)
    {
        var projectId = parent?.ProjectId ?? ResolveProjectId();
        if (projectId is null)
            return;

        if (!DialogService.ShowSuiteEditor(projectId.Value, null, parent?.Id))
            return;

        await RefreshAsync();
    }

    private async Task EditSuiteAsync(TestSuite? suite)
    {
        if (suite is null)
        {
            MessageBox.Show("Выберите тестовый набор.", "TestP",
                MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        if (!DialogService.ShowSuiteEditor(suite.ProjectId, suite))
            return;

        await RefreshAsync();
    }

    private async Task DeleteSuiteAsync(TestSuite? suite)
    {
        if (suite is null)
        {
            MessageBox.Show("Выберите тестовый набор.", "TestP",
                MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        var confirm = MessageBox.Show(
            $"Удалить набор «{suite.Name}»?\n\nВместе с ним будут удалены вложенные наборы, их кейсы и связанные тесты.",
            "Подтверждение удаления",
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning);

        if (confirm != MessageBoxResult.Yes)
            return;

        try
        {
            await SuitesRepository.DeleteAsync(suite.Id);
            _selectedSuite = null;
            await RefreshAsync();
        }
        catch (Exception ex)
        {
            StatusText = $"Не удалось удалить: {FormatError(ex)}";
        }
    }

    private async Task CreateCaseAsync()
    {
        if (SelectedSuite is null)
        {
            MessageBox.Show("Сначала выберите тестовый набор, в который нужно добавить кейс.",
                "TestP", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        if (!DialogService.ShowCaseEditor(SelectedSuite.ProjectId, SelectedSuite.Id, null))
            return;

        await RefreshAsync();
    }

    private async Task EditCaseAsync(TestCase? testCase)
    {
        if (testCase is null)
            return;

        if (!DialogService.ShowCaseEditor(testCase.ProjectId, testCase.SuiteId, testCase))
            return;

        await RefreshAsync();
    }

    private async Task DeleteCaseAsync(TestCase? testCase)
    {
        if (testCase is null)
            return;

        var confirm = MessageBox.Show(
            $"Удалить тест-кейс «{testCase.Title}»?\n\nОн также будет удалён из тестовых планов.",
            "Подтверждение удаления",
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning);

        if (confirm != MessageBoxResult.Yes)
            return;

        try
        {
            await CasesRepository.DeleteAsync(testCase.Id);
            await RefreshAsync();
        }
        catch (Exception ex)
        {
            StatusText = $"Не удалось удалить: {FormatError(ex)}";
        }
    }

    private void ApplyCaseFilter()
    {
        Cases.Clear();
        if (_selectedSuite is null)
        {
            OnPropertyChanged(nameof(SelectedSuiteTitle));
            return;
        }

        var suiteIds = new HashSet<int> { _selectedSuite.Id };
        if (_includeNested)
            CollectDescendants(_selectedSuite.Id, suiteIds);

        var query = _caseSearchText.Trim();
        foreach (var item in _allCases)
        {
            if (!suiteIds.Contains(item.SuiteId))
                continue;
            if (query.Length > 0 &&
                !item.Title.Contains(query, StringComparison.OrdinalIgnoreCase) &&
                !item.SuiteName.Contains(query, StringComparison.OrdinalIgnoreCase))
                continue;
            Cases.Add(item);
        }

        OnPropertyChanged(nameof(SelectedSuiteTitle));
    }

    private void CollectDescendants(int suiteId, HashSet<int> result)
    {
        foreach (var child in _allSuites.Where(s => s.ParentSuiteId == suiteId))
        {
            if (result.Add(child.Id))
                CollectDescendants(child.Id, result);
        }
    }

    private int? ResolveProjectId()
    {
        var id = State.SelectedProjectId ?? State.Projects.FirstOrDefault()?.Id;
        if (id is null)
            MessageBox.Show("Не выбран проект. Создайте проект или выберите его в верхней панели.",
                "TestP", MessageBoxButton.OK, MessageBoxImage.Information);
        return id;
    }
}

/// <summary>Узел дерева тестовых наборов.</summary>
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

// -----------------------------------------------------------------------------
// Тест-кейсы (общий список с деталями)
// -----------------------------------------------------------------------------
public sealed class CasesViewModel : ViewModelBase
{
    private readonly List<TestCase> _all = new();
    private string _searchText = string.Empty;
    private string _priorityFilter = "Все";
    private TestCase? _selectedCase;
    private string _statusText = string.Empty;

    public CasesViewModel()
    {
        RefreshCommand = new AsyncRelayCommand(_ => RefreshAsync());
        NewCaseCommand = new AsyncRelayCommand(_ => CreateCaseAsync());
        EditCaseCommand = new AsyncRelayCommand(parameter => EditCaseAsync(parameter as TestCase));
    }

    public ObservableCollection<TestCase> Cases { get; } = new();
    public List<string> PriorityOptions { get; } = new() { "Все", "High", "Medium", "Low" };

    public string SearchText
    {
        get => _searchText;
        set { if (SetProperty(ref _searchText, value)) ApplyFilter(); }
    }

    public string PriorityFilter
    {
        get => _priorityFilter;
        set { if (SetProperty(ref _priorityFilter, value)) ApplyFilter(); }
    }

    public TestCase? SelectedCase
    {
        get => _selectedCase;
        set => SetProperty(ref _selectedCase, value);
    }

    public string StatusText
    {
        get => _statusText;
        set => SetProperty(ref _statusText, value);
    }

    public ICommand RefreshCommand { get; }
    public ICommand NewCaseCommand { get; }
    public ICommand EditCaseCommand { get; }

    private async Task CreateCaseAsync()
    {
        var projectId = State.SelectedProjectId ?? State.Projects.FirstOrDefault()?.Id;
        if (projectId is null)
        {
            MessageBox.Show("Не выбран проект. Создайте проект или выберите его в верхней панели.",
                "TestP", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        if (!DialogService.ShowCaseEditor(projectId, null, null))
            return;

        await RefreshAsync();
    }

    private async Task EditCaseAsync(TestCase? testCase)
    {
        if (testCase is null)
            return;

        if (!DialogService.ShowCaseEditor(testCase.ProjectId, testCase.SuiteId, testCase))
            return;

        await RefreshAsync();
    }

    public override async Task RefreshAsync()
    {
        try
        {
            var cases = await CasesRepository.GetAllAsync(null);
            var allowedProjects = State.IsAdmin ? null : State.VisibleProjectIds;
            _all.Clear();
            _all.AddRange(cases
                .Where(c => allowedProjects is null || allowedProjects.Contains(c.ProjectId))
                .Where(c => !State.SelectedProjectId.HasValue ||
                            c.ProjectId == State.SelectedProjectId.Value));
            ApplyFilter();
            StatusText = $"Кейсов: {Cases.Count}";
        }
        catch (Exception ex)
        {
            StatusText = FormatError(ex);
        }
    }

    private void ApplyFilter()
    {
        Cases.Clear();
        var query = _searchText.Trim();
        foreach (var item in _all)
        {
            if (query.Length > 0 &&
                !item.Title.Contains(query, StringComparison.OrdinalIgnoreCase) &&
                !item.SuiteName.Contains(query, StringComparison.OrdinalIgnoreCase))
                continue;
            if (_priorityFilter != "Все" && item.Priority != _priorityFilter)
                continue;
            Cases.Add(item);
        }
    }
}

// -----------------------------------------------------------------------------
// Тестовые планы
// -----------------------------------------------------------------------------
public sealed class PlansViewModel : ViewModelBase
{
    private readonly List<TestPlan> _all = new();
    private string _searchText = string.Empty;
    private bool _onlyActive;
    private string _statusText = string.Empty;

    public PlansViewModel()
    {
        RefreshCommand = new AsyncRelayCommand(_ => RefreshAsync());
        NewPlanCommand = new AsyncRelayCommand(_ => CreatePlanAsync());
        EditPlanCommand = new AsyncRelayCommand(parameter => EditPlanAsync(parameter as TestPlan));
        DeletePlanCommand = new AsyncRelayCommand(parameter => DeletePlanAsync(parameter as TestPlan));
        OpenResultsCommand = new AsyncRelayCommand(parameter => OpenResultsAsync(parameter as TestPlan));
    }

    public ObservableCollection<TestPlan> Plans { get; } = new();
    public List<TestStatus> Statuses => State.Statuses;

    public string SearchText
    {
        get => _searchText;
        set { if (SetProperty(ref _searchText, value)) ApplyFilter(); }
    }

    public bool OnlyActive
    {
        get => _onlyActive;
        set { if (SetProperty(ref _onlyActive, value)) ApplyFilter(); }
    }

    public string StatusText
    {
        get => _statusText;
        set => SetProperty(ref _statusText, value);
    }

    public ICommand RefreshCommand { get; }
    public ICommand NewPlanCommand { get; }
    public ICommand EditPlanCommand { get; }
    public ICommand DeletePlanCommand { get; }
    public ICommand OpenResultsCommand { get; }

    private async Task CreatePlanAsync()
    {
        var projectId = State.SelectedProjectId ?? State.Projects.FirstOrDefault()?.Id;
        if (projectId is null)
        {
            MessageBox.Show("Не выбран проект. Создайте проект или выберите его в верхней панели.",
                "TestP", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        if (!DialogService.ShowPlanEditor(projectId.Value, null, out var createdPlanId))
            return;

        await RefreshAsync();

        if (createdPlanId is int planId)
        {
            DialogService.ShowPlanResults(planId);
            await RefreshAsync();
        }
    }

    private async Task EditPlanAsync(TestPlan? plan)
    {
        if (plan is null)
            return;

        if (!DialogService.ShowPlanEditor(plan.ProjectId, plan, out _))
            return;

        await RefreshAsync();
    }

    private async Task OpenResultsAsync(TestPlan? plan)
    {
        if (plan is null)
            return;

        DialogService.ShowPlanResults(plan.Id);
        await RefreshAsync();
    }

    private async Task DeletePlanAsync(TestPlan? plan)
    {
        if (plan is null)
            return;

        var confirm = MessageBox.Show(
            $"Удалить тест-план «{plan.Name}»?\n\nВместе с ним будут удалены прогоны, тесты и результаты.",
            "Подтверждение удаления",
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning);

        if (confirm != MessageBoxResult.Yes)
            return;

        try
        {
            await PlansRepository.DeleteAsync(plan.Id);
            await RefreshAsync();
        }
        catch (Exception ex)
        {
            StatusText = $"Не удалось удалить: {FormatError(ex)}";
        }
    }

    public override async Task RefreshAsync()
    {
        try
        {
            var plans = await PlansRepository.GetAllAsync(State.SelectedProjectId);
            var allowedProjects = State.IsAdmin ? null : State.VisibleProjectIds;
            if (allowedProjects is not null)
                plans = plans.Where(p => allowedProjects.Contains(p.ProjectId)).ToList();

            _all.Clear();
            _all.AddRange(plans);
            ApplyFilter();
            OnPropertyChanged(nameof(Statuses));
            StatusText = $"Планов: {Plans.Count} · Тестов: {Plans.Sum(p => p.TotalTests)}";
        }
        catch (Exception ex)
        {
            StatusText = FormatError(ex);
        }
    }

    private void ApplyFilter()
    {
        Plans.Clear();
        var query = _searchText.Trim();
        foreach (var plan in _all)
        {
            if (query.Length > 0 &&
                !plan.Name.Contains(query, StringComparison.OrdinalIgnoreCase) &&
                !plan.ProjectName.Contains(query, StringComparison.OrdinalIgnoreCase))
                continue;
            if (_onlyActive && !plan.IsActive)
                continue;
            Plans.Add(plan);
        }
    }
}

// -----------------------------------------------------------------------------
// Пользователи
// -----------------------------------------------------------------------------
public sealed class UsersViewModel : ViewModelBase
{
    private readonly List<TestUser> _all = new();
    private string _searchText = string.Empty;
    private string _statusText = string.Empty;

    public UsersViewModel()
    {
        RefreshCommand = new AsyncRelayCommand(_ => RefreshAsync());
        NewUserCommand = new AsyncRelayCommand(_ => CreateUserAsync());
        EditUserCommand = new AsyncRelayCommand(parameter => EditUserAsync(parameter as TestUser));
        DeleteUserCommand = new AsyncRelayCommand(parameter => DeleteUserAsync(parameter as TestUser));
    }

    public ObservableCollection<TestUser> Users { get; } = new();

    public string SearchText
    {
        get => _searchText;
        set { if (SetProperty(ref _searchText, value)) ApplyFilter(); }
    }

    public string StatusText
    {
        get => _statusText;
        set => SetProperty(ref _statusText, value);
    }

    public ICommand RefreshCommand { get; }
    public ICommand NewUserCommand { get; }
    public ICommand EditUserCommand { get; }
    public ICommand DeleteUserCommand { get; }

    /// <summary>Управление пользователями доступно только администратору.</summary>
    public bool CanManageUsers => State.IsAdmin;

    private bool EnsureCanManage()
    {
        if (State.IsAdmin)
            return true;

        MessageBox.Show("Управление пользователями доступно только администратору.",
            "TestP", MessageBoxButton.OK, MessageBoxImage.Information);
        return false;
    }

    private async Task CreateUserAsync()
    {
        if (!EnsureCanManage())
            return;

        if (!DialogService.ShowUserEditor(null))
            return;

        await RefreshAsync();
    }

    private async Task EditUserAsync(TestUser? user)
    {
        if (user is null || !EnsureCanManage())
            return;

        if (!DialogService.ShowUserEditor(user))
            return;

        await RefreshAsync();
    }

    private async Task DeleteUserAsync(TestUser? user)
    {
        if (user is null || !EnsureCanManage())
            return;

        if (State.CurrentUser?.Id == user.Id)
        {
            MessageBox.Show("Нельзя удалить текущего пользователя.",
                "TestP", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var confirm = MessageBox.Show(
            $"Удалить пользователя «{user.FullName}»?",
            "Подтверждение удаления",
            MessageBoxButton.YesNo,
            MessageBoxImage.Question);

        if (confirm != MessageBoxResult.Yes)
            return;

        try
        {
            await UsersRepository.DeleteAsync(user.Id);
            await RefreshAsync();
        }
        catch (Exception ex)
        {
            StatusText = $"Не удалось удалить: {FormatError(ex)}";
        }
    }

    public override async Task RefreshAsync()
    {
        try
        {
            var users = await UsersRepository.GetAllAsync();
            _all.Clear();
            _all.AddRange(users);
            ApplyFilter();
            StatusText = $"Пользователей: {Users.Count}";
        }
        catch (Exception ex)
        {
            StatusText = FormatError(ex);
        }
    }

    private void ApplyFilter()
    {
        Users.Clear();
        var query = _searchText.Trim();
        foreach (var user in _all)
        {
            if (query.Length > 0 &&
                !user.FullName.Contains(query, StringComparison.OrdinalIgnoreCase) &&
                !user.Email.Contains(query, StringComparison.OrdinalIgnoreCase) &&
                !user.UserName.Contains(query, StringComparison.OrdinalIgnoreCase))
                continue;
            Users.Add(user);
        }
    }
}

// -----------------------------------------------------------------------------
// Уведомления
// -----------------------------------------------------------------------------
public sealed class NotificationsViewModel : ViewModelBase
{
    private string _statusText = string.Empty;

    public NotificationsViewModel()
    {
        RefreshCommand = new AsyncRelayCommand(_ => RefreshAsync());
        CreateNotificationCommand = new AsyncRelayCommand(_ => CreateNotificationAsync());
        DeleteNotificationCommand = new AsyncRelayCommand(parameter => DeleteNotificationAsync(parameter as NotificationItem));
    }

    public ObservableCollection<NotificationItem> Notifications { get; } = new();

    public bool IsAdmin => State.IsAdmin;

    public string StatusText
    {
        get => _statusText;
        set => SetProperty(ref _statusText, value);
    }

    public ICommand RefreshCommand { get; }
    public ICommand CreateNotificationCommand { get; }
    public ICommand DeleteNotificationCommand { get; }

    public override async Task RefreshAsync()
    {
        try
        {
            var items = await NotificationsRepository.GetAllAsync();
            Notifications.Clear();
            foreach (var item in items)
                Notifications.Add(item);

            StatusText = $"Уведомлений: {Notifications.Count}";
        }
        catch (Exception ex)
        {
            StatusText = FormatError(ex);
        }
    }

    private async Task CreateNotificationAsync()
    {
        if (!State.IsAdmin)
            return;

        if (!DialogService.ShowNotificationEditor())
            return;

        await RefreshAsync();
    }

    private async Task DeleteNotificationAsync(NotificationItem? item)
    {
        if (!State.IsAdmin || item is null)
            return;

        var confirm = MessageBox.Show(
            "Удалить уведомление?\n\nДействие необратимо.",
            "Подтверждение удаления",
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning);

        if (confirm != MessageBoxResult.Yes)
            return;

        try
        {
            await NotificationsRepository.DeleteAsync(item.Id);
            await RefreshAsync();
        }
        catch (Exception ex)
        {
            StatusText = FormatError(ex);
        }
    }
}

// -----------------------------------------------------------------------------
// Профиль
// -----------------------------------------------------------------------------
public sealed class ProfileViewModel : ViewModelBase
{
    private string _theme = ThemeManager.Current;
    private string _statusText = string.Empty;

    public ProfileViewModel()
    {
        SaveCommand = new RelayCommand(_ =>
            StatusText = "Настройки сохранены в текущей сессии");
    }

    public TestUser? CurrentUser => State.CurrentUser;

    public List<string> ThemeOptions { get; } = new() { "Light", "Dark" };

    public string Theme
    {
        get => _theme;
        set
        {
            if (!SetProperty(ref _theme, value))
                return;
            ThemeManager.Apply(value);
            StatusText = $"Тема: {value}";
        }
    }

    public string StatusText
    {
        get => _statusText;
        set => SetProperty(ref _statusText, value);
    }

    public ICommand SaveCommand { get; }

    public override Task RefreshAsync()
    {
        OnPropertyChanged(nameof(CurrentUser));
        return Task.CompletedTask;
    }
}

// -----------------------------------------------------------------------------
// Страница проекта: Обзор / Тестовые наборы / Тест планы
// -----------------------------------------------------------------------------
public sealed class ProjectDetailViewModel : ViewModelBase
{
    private Project? _project;
    private int _selectedTabIndex;
    private string _statusText = string.Empty;

    public ProjectDetailViewModel()
    {
        Suites = new SuitesViewModel();
        Plans = new PlansViewModel();

        BackCommand = new RelayCommand(_ =>
        {
            State.ProjectDetailTab = "overview";
            State.RequestNavigation("projects");
        });
        EditProjectCommand = new AsyncRelayCommand(_ => EditProjectAsync());
        DeleteProjectCommand = new AsyncRelayCommand(_ => DeleteProjectAsync());
        ToggleFavoriteCommand = new AsyncRelayCommand(_ => ToggleFavoriteAsync());
        NewSuiteCommand = new AsyncRelayCommand(_ => CreateSuiteAsync());
        NewPlanCommand = new AsyncRelayCommand(_ => CreatePlanAsync());
        ShowSuitesCommand = new RelayCommand(_ => SelectedTabIndex = 1);
        ShowPlansCommand = new RelayCommand(_ => SelectedTabIndex = 2);
    }

    public Project? Project
    {
        get => _project;
        private set
        {
            if (SetProperty(ref _project, value))
            {
                OnPropertyChanged(nameof(HasProject));
                OnPropertyChanged(nameof(ProjectDescription));
            }
        }
    }

    public bool HasProject => _project is not null;

    public string ProjectDescription => string.IsNullOrWhiteSpace(_project?.Description)
        ? "Описание проекта пока не заполнено."
        : _project!.Description!;

    public ObservableCollection<TestSuite> RecentSuites { get; } = new();
    public ObservableCollection<TestPlan> RecentPlans { get; } = new();

    public SuitesViewModel Suites { get; }
    public PlansViewModel Plans { get; }

    public int SelectedTabIndex
    {
        get => _selectedTabIndex;
        set => SetProperty(ref _selectedTabIndex, value);
    }

    public string StatusText
    {
        get => _statusText;
        set => SetProperty(ref _statusText, value);
    }

    public ICommand BackCommand { get; }
    public ICommand EditProjectCommand { get; }
    public ICommand DeleteProjectCommand { get; }
    public ICommand ToggleFavoriteCommand { get; }
    public ICommand NewSuiteCommand { get; }
    public ICommand NewPlanCommand { get; }
    public ICommand ShowSuitesCommand { get; }
    public ICommand ShowPlansCommand { get; }

    public override async Task RefreshAsync()
    {
        try
        {
            if (State.SelectedProjectId is not int projectId)
            {
                StatusText = "Проект не выбран.";
                return;
            }

            var project = await ProjectsRepository.GetByIdAsync(projectId);
            if (project is null)
            {
                StatusText = "Проект не найден — возможно, он был удалён.";
                Project = null;
                return;
            }

            if (!State.IsAdmin && project.CreatedByUserId != State.CurrentUser?.Id)
            {
                Project = null;
                StatusText = "Нет доступа к этому проекту.";
                return;
            }

            Project = project;

            var suites = await SuitesRepository.GetAllAsync(projectId);
            RecentSuites.Clear();
            foreach (var suite in suites.Take(6))
                RecentSuites.Add(suite);

            var plans = await PlansRepository.GetAllAsync(projectId);
            RecentPlans.Clear();
            foreach (var plan in plans.Take(6))
                RecentPlans.Add(plan);

            SelectedTabIndex = State.ProjectDetailTab switch
            {
                "suites" => 1,
                "plans" => 2,
                _ => 0
            };

            await Suites.RefreshAsync();
            await Plans.RefreshAsync();

            StatusText = $"Наборов: {project.SuiteCount} · Кейсов: {project.CaseCount} · Планов: {project.PlanCount}";
        }
        catch (Exception ex)
        {
            StatusText = FormatError(ex);
        }
    }

    private async Task EditProjectAsync()
    {
        if (_project is null)
            return;

        if (!DialogService.ShowProjectEditor(_project))
            return;

        await RefreshAsync();
        State.NotifyProjectsChanged();
    }

    private async Task DeleteProjectAsync()
    {
        if (_project is null)
            return;

        var confirm = MessageBox.Show(
            $"Удалить проект «{_project.Name}»?\n\nВместе с ним будут удалены все наборы, кейсы, планы и результаты тестов.",
            "Подтверждение удаления",
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning);

        if (confirm != MessageBoxResult.Yes)
            return;

        try
        {
            await ProjectsRepository.DeleteAsync(_project.Id);
            State.SelectedProjectId = null;
            State.NotifyProjectsChanged();
            State.RequestNavigation("projects");
        }
        catch (Exception ex)
        {
            StatusText = $"Не удалось удалить: {FormatError(ex)}";
        }
    }

    private async Task ToggleFavoriteAsync()
    {
        if (_project is null)
            return;

        try
        {
            await ProjectsRepository.SetFavoriteAsync(_project.Id, !_project.IsFavorite);
            await RefreshAsync();
            State.NotifyProjectsChanged();
        }
        catch (Exception ex)
        {
            StatusText = FormatError(ex);
        }
    }

    private async Task CreateSuiteAsync()
    {
        if (_project is null)
            return;

        if (!DialogService.ShowSuiteEditor(_project.Id, null))
            return;

        await RefreshAsync();
    }

    private async Task CreatePlanAsync()
    {
        if (_project is null)
            return;

        if (!DialogService.ShowPlanEditor(_project.Id, null, out var createdPlanId))
            return;

        await RefreshAsync();

        if (createdPlanId is int planId)
        {
            DialogService.ShowPlanResults(planId);
            await RefreshAsync();
        }
    }
}

// -----------------------------------------------------------------------------
// О системе / глоссарий
// -----------------------------------------------------------------------------
public sealed class AboutViewModel : ViewModelBase
{
    public AboutViewModel()
    {
        Glossary = new List<GlossaryItem>
        {
            new("TMS (Test Management System)", "Система управления тестированием."),
            new("Test Case (тест-кейс)", "Объект системы, представляющий тестовый сценарий проверки."),
            new("Test Suite (тестовый набор)", "Набор, предназначенный для хранения тест-кейсов, объединённых по признаку."),
            new("Test Plan (тест-план)", "Набор тестов, выбранных для выполнения."),
            new("Test Run (тестовый прогон)", "Группа тестов в рамках плана на определённой версии или стадии тестирования."),
            new("Test (тест)", "Связь между тест-кейсом, добавленным в план, и результатом его выполнения."),
            new("Test Result (результат)", "Результат выполнения тест-кейса со статусом PASSED / FAILED / SKIPPED и др.")
        };
    }

    public string Version => "TestP 1.0 (прототип)";
    public List<GlossaryItem> Glossary { get; }

    public sealed record GlossaryItem(string Term, string Definition);
}

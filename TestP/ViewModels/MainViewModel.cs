using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using TestP.Data;
using TestP.Models;
using TestP.Views;

namespace TestP.ViewModels;

/// <summary>Главная модель окна: навигация, верхняя панель, общее состояние.</summary>
public sealed class MainViewModel : ViewModelBase
{
    private readonly Dictionary<string, ViewModelBase> _pages;
    private readonly Dictionary<string, Func<UserControl>> _pageFactories;
    private object? _currentView;
    private NavigationItem? _selectedNavigation;
    private string _statusText = string.Empty;
    private int? _selectedProjectId;

    public MainViewModel()
    {
        var projects = new ProjectsViewModel();
        var suites = new SuitesViewModel();
        var plans = new PlansViewModel();
        var projectDetail = new ProjectDetailViewModel();
        var users = new UsersViewModel();
        var notifications = new NotificationsViewModel();
        var profile = new ProfileViewModel();
        var about = new AboutViewModel();

        _pages = new Dictionary<string, ViewModelBase>
        {
            ["projects"] = projects,
            ["project"] = projectDetail,
            ["suites"] = suites,
            ["plans"] = plans,
            ["users"] = users,
            ["notifications"] = notifications,
            ["profile"] = profile,
            ["about"] = about
        };

        _pageFactories = new Dictionary<string, Func<UserControl>>
        {
            ["projects"] = () => new ProjectsView(projects),
            ["project"] = () => new ProjectDetailView(projectDetail),
            ["suites"] = () => new SuitesView(suites),
            ["plans"] = () => new PlansView(plans),
            ["users"] = () => new UsersView(users),
            ["notifications"] = () => new NotificationsView(notifications),
            ["profile"] = () => new ProfileView(profile),
            ["about"] = () => new AboutView(about)
        };

        Navigation = new ObservableCollection<NavigationItem>
        {
            new() { Key = "projects",      Title = "Проекты",             Icon = "◆", Group = "Работа" },
            new() { Key = "suites",        Title = "Наборы и кейсы",      Icon = "▦", Group = "Работа" },
            new() { Key = "plans",         Title = "Тест Планы",          Icon = "▣", Group = "Работа" },
            new() { Key = "notifications", Title = "Уведомления",         Icon = "★", Group = "Система" },
            new() { Key = "users",         Title = "Пользователи",        Icon = "☻", Group = "Администрирование" },
            new() { Key = "profile",       Title = "Профиль",             Icon = "⚙", Group = "Администрирование" },
            new() { Key = "about",         Title = "О системе",           Icon = "?", Group = "Администрирование" }
        };

        Projects = new ObservableCollection<Project>();
        ExitCommand = new RelayCommand(_ => State.RequestLogout());
        RefreshCommand = new AsyncRelayCommand(async _ =>
        {
            await LoadSharedDataAsync();
            await RefreshCurrentAsync();
        });

        AppState.Instance.NavigationRequested += key =>
        {
            if (_pageFactories.ContainsKey(key))
                Navigate(key);
        };

        AppState.Instance.ProjectsChanged += () => _ = LoadSharedDataAsync();
    }

    public ObservableCollection<NavigationItem> Navigation { get; }
    public ObservableCollection<Project> Projects { get; }

    public object? CurrentView
    {
        get => _currentView;
        private set => SetProperty(ref _currentView, value);
    }

    public NavigationItem? SelectedNavigation
    {
        get => _selectedNavigation;
        set
        {
            if (value is not null && SetProperty(ref _selectedNavigation, value))
                Navigate(value.Key);
        }
    }

    public string StatusText
    {
        get => _statusText;
        private set => SetProperty(ref _statusText, value);
    }

    public int? SelectedProjectId
    {
        get => _selectedProjectId;
        set
        {
            if (!SetProperty(ref _selectedProjectId, value))
                return;
            State.SelectedProjectId = value;
            _ = RefreshCurrentAsync();
        }
    }

    public string UserDisplayName =>
        State.CurrentUser is null ? "Пользователь" : State.CurrentUser.FullName;

    public string UserRole =>
        State.CurrentUser?.RoleDisplay ?? string.Empty;

    public string UserInitials
    {
        get
        {
            var name = State.CurrentUser?.UserName ?? "U";
            return name.Length >= 2 ? name[..2].ToUpperInvariant() : name.ToUpperInvariant();
        }
    }

    public ICommand ExitCommand { get; }
    public ICommand RefreshCommand { get; }

    public async Task InitializeAsync()
    {
        var connected = await Db.TestConnectionAsync();
        StatusText = connected
            ? "Подключение к SQL Server установлено"
            : "Нет подключения к SQL Server — проверьте сервер в appsettings.json";

        if (connected)
        {
            await LoadSharedDataAsync();
            Navigate("projects");
        }
        else
        {
            CurrentView = new ProjectsView((ProjectsViewModel)_pages["projects"]);
            _selectedNavigation = Navigation.First();
            OnPropertyChanged(nameof(SelectedNavigation));
        }
    }

    private async Task LoadSharedDataAsync()
    {
        try
        {
            var statusesTask = StatusesRepository.GetAllAsync();
            var projectsTask = ProjectsRepository.GetAllAsync(
                ownerUserId: State.IsAdmin ? null : State.CurrentUser?.Id);
            await Task.WhenAll(statusesTask, projectsTask);

            State.Statuses = await statusesTask;
            State.Projects = await projectsTask;

            Projects.Clear();
            foreach (var project in State.Projects)
                Projects.Add(project);

            OnPropertyChanged(nameof(UserDisplayName));
            OnPropertyChanged(nameof(UserRole));
            OnPropertyChanged(nameof(UserInitials));
        }
        catch (Exception ex)
        {
            StatusText = FormatError(ex);
        }
    }

    private void Navigate(string key)
    {
        if (!_pageFactories.TryGetValue(key, out var factory))
            return;

        if (key == "project" && _selectedProjectId != State.SelectedProjectId)
        {
            _selectedProjectId = State.SelectedProjectId;
            OnPropertyChanged(nameof(SelectedProjectId));
        }

        CurrentView = factory();

        var navKey = key == "project" ? "projects" : key;
        var item = Navigation.FirstOrDefault(n => n.Key == navKey);
        if (item is not null && !ReferenceEquals(_selectedNavigation, item))
        {
            _selectedNavigation = item;
            OnPropertyChanged(nameof(SelectedNavigation));
        }

        _ = _pages[key].RefreshAsync();
    }

    private async Task RefreshCurrentAsync()
    {
        if (_selectedNavigation is not null && _pages.TryGetValue(_selectedNavigation.Key, out var page))
            await page.RefreshAsync();
    }
}

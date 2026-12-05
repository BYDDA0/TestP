using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using Microsoft.Data.SqlClient;
using TestP.Data;
using TestP.Models;

namespace TestP.ViewModels;

/// <summary>Общие данные приложения: выбранный проект, пользователь, справочники.</summary>
public sealed class AppState
{
    public static AppState Instance { get; } = new();

    private AppState() { }

    public int? SelectedProjectId { get; set; }
    public List<Project> Projects { get; set; } = new();
    public TestUser? CurrentUser { get; set; }
    public List<TestStatus> Statuses { get; set; } = new();

    /// <summary>Текущий пользователь — администратор (полный доступ).</summary>
    public bool IsAdmin =>
        string.Equals(CurrentUser?.Role, "Admin", StringComparison.OrdinalIgnoreCase);

    /// <summary>Проекты, доступные текущему пользователю (для обычных пользователей — только свои).</summary>
    public HashSet<int> VisibleProjectIds => Projects.Select(p => p.Id).ToHashSet();

    /// <summary>Вкладка, которую нужно открыть на странице проекта.</summary>
    public string ProjectDetailTab { get; set; } = "overview";

    public event Action<string>? NavigationRequested;

    /// <summary>Проекты изменились (создание/редактирование/удаление).</summary>
    public event Action? ProjectsChanged;

    /// <summary>Запрошен выход из учётной записи (возврат к окну входа).</summary>
    public event Action? LogoutRequested;

    public void RequestNavigation(string pageKey) => NavigationRequested?.Invoke(pageKey);

    public void NotifyProjectsChanged() => ProjectsChanged?.Invoke();

    public void RequestLogout() => LogoutRequested?.Invoke();

    /// <summary>Сбрасывает состояние сессии перед возвратом к окну входа.</summary>
    public void ResetSession()
    {
        CurrentUser = null;
        SelectedProjectId = null;
        ProjectDetailTab = "overview";
        Projects.Clear();
        Statuses.Clear();

        // Старые модели представления больше не нужны — отписываем их от событий.
        NavigationRequested = null;
        ProjectsChanged = null;
    }
}

public abstract class ViewModelBase : INotifyPropertyChanged
{
    protected AppState State => AppState.Instance;

    public event PropertyChangedEventHandler? PropertyChanged;

    protected virtual void OnPropertyChanged([CallerMemberName] string? propertyName = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));

    protected bool SetProperty<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value))
            return false;

        field = value;
        OnPropertyChanged(propertyName);
        return true;
    }

    public virtual Task RefreshAsync() => Task.CompletedTask;

    protected static string FormatError(Exception ex) =>
        ex is SqlException sql
            ? $"Ошибка SQL Server: {sql.Message}"
            : ex.Message;
}

public class RelayCommand : ICommand
{
    private readonly Action<object?> _execute;
    private readonly Func<object?, bool>? _canExecute;

    public RelayCommand(Action<object?> execute, Func<object?, bool>? canExecute = null)
    {
        _execute = execute;
        _canExecute = canExecute;
    }

    public event EventHandler? CanExecuteChanged;

    public bool CanExecute(object? parameter) => _canExecute?.Invoke(parameter) ?? true;

    public void Execute(object? parameter) => _execute(parameter);

    public void RaiseCanExecuteChanged() => CanExecuteChanged?.Invoke(this, EventArgs.Empty);
}

public sealed class AsyncRelayCommand : ICommand
{
    private readonly Func<object?, Task> _execute;
    private readonly Func<object?, bool>? _canExecute;
    private bool _isRunning;

    public AsyncRelayCommand(Func<object?, Task> execute, Func<object?, bool>? canExecute = null)
    {
        _execute = execute;
        _canExecute = canExecute;
    }

    public event EventHandler? CanExecuteChanged;

    public bool CanExecute(object? parameter) => !_isRunning && (_canExecute?.Invoke(parameter) ?? true);

    public async void Execute(object? parameter)
    {
        if (!CanExecute(parameter))
            return;

        _isRunning = true;
        RaiseCanExecuteChanged();
        try
        {
            await _execute(parameter);
        }
        finally
        {
            _isRunning = false;
            RaiseCanExecuteChanged();
        }
    }

    public void RaiseCanExecuteChanged() => CanExecuteChanged?.Invoke(this, EventArgs.Empty);
}

public sealed class NavigationItem
{
    public string Key { get; init; } = string.Empty;
    public string Title { get; init; } = string.Empty;
    public string Icon { get; init; } = string.Empty;
    public string Group { get; init; } = "Основное";
}

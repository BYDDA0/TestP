using System.IO;
using System.Windows;
using TestP.Data;
using TestP.Services;
using TestP.ViewModels;

namespace TestP;

/// <summary>Точка входа приложения.</summary>
public partial class App : Application
{
    private static readonly string CrashLogPath =
        Path.Combine(Path.GetTempPath(), "TestP-crash.log");

    private bool _isLoggingOut;

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        DispatcherUnhandledException += (_, args) =>
        {
            LogException(args.Exception);
            MessageBox.Show(
                $"Произошла ошибка: {args.Exception.Message}\n\nПодробности записаны в:\n{CrashLogPath}",
                "TestP — ошибка",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
            args.Handled = true;
        };

        AppDomain.CurrentDomain.UnhandledException += (_, args) =>
        {
            if (args.ExceptionObject is Exception exception)
                LogException(exception);
        };

        ThemeManager.Apply(DatabaseSettings.Load().DefaultTheme);

        AppState.Instance.LogoutRequested += OnLogoutRequested;

        await ShowLoginAndMainAsync();
    }

    /// <summary>Показывает окно входа, затем главное окно текущего пользователя.</summary>
    private async Task ShowLoginAndMainAsync()
    {
        // Пока открыто окно входа, приложение не должно завершаться
        // при закрытии этого окна — иначе отмена входа уронит процесс раньше времени.
        ShutdownMode = ShutdownMode.OnExplicitShutdown;

        var login = new Dialogs.LoginWindow();
        if (login.ShowDialog() != true)
        {
            Shutdown();
            return;
        }

        ShutdownMode = ShutdownMode.OnMainWindowClose;

        var viewModel = new MainViewModel();
        var window = new MainWindow
        {
            DataContext = viewModel
        };

        MainWindow = window;
        window.Show();

        try
        {
            await viewModel.InitializeAsync();
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "TestP — ошибка запуска", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private async void OnLogoutRequested()
    {
        if (_isLoggingOut)
            return;

        _isLoggingOut = true;
        try
        {
            await LogoutAsync();
        }
        finally
        {
            _isLoggingOut = false;
        }
    }

    /// <summary>Закрывает сессию пользователя и возвращает к окну входа.</summary>
    private async Task LogoutAsync()
    {
        // Не завершать приложение, когда закрывается главное окно.
        ShutdownMode = ShutdownMode.OnExplicitShutdown;

        var window = MainWindow;
        MainWindow = null;
        window?.Close();

        AppState.Instance.ResetSession();

        await ShowLoginAndMainAsync();
    }

    private static void LogException(Exception exception)
    {
        try
        {
            File.AppendAllText(
                CrashLogPath,
                $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {exception}{Environment.NewLine}{Environment.NewLine}");
        }
        catch
        {
            // Логирование не должно мешать работе приложения.
        }
    }
}

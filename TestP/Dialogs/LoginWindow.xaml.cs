using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Input;
using TestP.Data;
using TestP.ViewModels;

namespace TestP.Dialogs;

/// <summary>Окно входа: проверяет логин и пароль и сохраняет текущего пользователя.</summary>
public partial class LoginWindow : Window
{
    private static readonly string RememberedUserPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "TestP",
        "remembered-user.txt");

    private const string RememberedUserKey = "user";
    private const string RememberedPasswordKey = "password";

    private bool _passwordVisible;

    public LoginWindow()
    {
        InitializeComponent();
        Loaded += OnLoaded;
        PreviewKeyDown += OnPreviewKeyDown;

        LoadRememberedUser();
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        if (UserNameBox.Text.Length > 0)
        {
            if (_passwordVisible)
                VisiblePasswordBox.Focus();
            else
                PasswordBox.Focus();
        }
        else
        {
            UserNameBox.Focus();
        }
    }

    private void OnPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
            Close();
    }

    private void Header_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ButtonState != MouseButtonState.Pressed)
            return;

        try
        {
            DragMove();
        }
        catch (InvalidOperationException)
        {
            // Кнопка мыши отпущена до начала перетаскивания.
        }
    }

    private void Close_Click(object sender, RoutedEventArgs e) => Close();

    private async void Login_Click(object sender, RoutedEventArgs e)
    {
        await SignInAsync();
    }

    private async void PasswordBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter)
            return;

        e.Handled = true;
        await SignInAsync();
    }

    private void UserNameBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter)
            return;

        e.Handled = true;
        if (_passwordVisible)
            VisiblePasswordBox.Focus();
        else
            PasswordBox.Focus();
    }

    private void TogglePassword_Click(object sender, RoutedEventArgs e)
    {
        _passwordVisible = !_passwordVisible;

        if (_passwordVisible)
        {
            VisiblePasswordBox.Text = PasswordBox.Password;
            PasswordBox.Visibility = Visibility.Collapsed;
            VisiblePasswordBox.Visibility = Visibility.Visible;
            EyeSlash.Visibility = Visibility.Collapsed;
            VisiblePasswordBox.Focus();
            VisiblePasswordBox.CaretIndex = VisiblePasswordBox.Text.Length;
        }
        else
        {
            PasswordBox.Password = VisiblePasswordBox.Text;
            VisiblePasswordBox.Visibility = Visibility.Collapsed;
            PasswordBox.Visibility = Visibility.Visible;
            EyeSlash.Visibility = Visibility.Visible;
            PasswordBox.Focus();
        }

        AutomationProperties.SetName(
            TogglePasswordButton,
            _passwordVisible ? "Скрыть пароль" : "Показать пароль");
    }

    private async Task SignInAsync()
    {
        ErrorText.Visibility = Visibility.Collapsed;

        var userName = UserNameBox.Text.Trim();
        var password = GetPassword();

        if (userName.Length == 0 || password.Length == 0)
        {
            ShowError("Введите имя пользователя и пароль.");
            return;
        }

        LoginButton.IsEnabled = false;
        LoginButton.Content = "ВХОД...";

        try
        {
            var user = await UsersRepository.AuthenticateAsync(userName, password);
            if (user is null)
            {
                ShowError("Неверный логин или пароль, либо учётная запись отключена.");
                ClearPassword();
                return;
            }

            AppState.Instance.CurrentUser = user;
            SaveRememberedUser(userName, password, RememberCheckBox.IsChecked == true);
            DialogResult = true;
        }
        catch (Exception ex)
        {
            ShowError($"Не удалось выполнить вход: {ex.Message}");
        }
        finally
        {
            LoginButton.IsEnabled = true;
            LoginButton.Content = "ВОЙТИ";
        }
    }

    private string GetPassword() =>
        _passwordVisible ? VisiblePasswordBox.Text : PasswordBox.Password;

    private void ClearPassword()
    {
        PasswordBox.Clear();
        VisiblePasswordBox.Clear();

        if (_passwordVisible)
            VisiblePasswordBox.Focus();
        else
            PasswordBox.Focus();
    }

    private void ShowError(string message)
    {
        ErrorText.Text = message;
        ErrorText.Visibility = Visibility.Visible;
    }

    private void LoadRememberedUser()
    {
        try
        {
            if (!File.Exists(RememberedUserPath))
                return;

            string? userName = null;
            string? protectedPassword = null;

            foreach (var line in File.ReadAllLines(RememberedUserPath))
            {
                var separator = line.IndexOf('=');
                if (separator <= 0)
                    continue;

                var key = line[..separator].Trim();
                var value = line[(separator + 1)..].Trim();

                if (string.Equals(key, RememberedUserKey, StringComparison.OrdinalIgnoreCase))
                    userName = value;
                else if (string.Equals(key, RememberedPasswordKey, StringComparison.OrdinalIgnoreCase))
                    protectedPassword = value;
            }

            // Совместимость со старым форматом, где файл содержал только логин.
            userName ??= File.ReadAllText(RememberedUserPath).Trim();
            if (string.IsNullOrEmpty(userName))
                return;

            UserNameBox.Text = userName;
            RememberCheckBox.IsChecked = true;

            if (!string.IsNullOrEmpty(protectedPassword))
            {
                var password = UnprotectPassword(protectedPassword);
                if (!string.IsNullOrEmpty(password))
                {
                    PasswordBox.Password = password;
                    VisiblePasswordBox.Text = password;
                }
            }
        }
        catch
        {
            // Сохранённые данные для входа не критичны.
        }
    }

    private static void SaveRememberedUser(string userName, string password, bool remember)
    {
        try
        {
            if (remember)
            {
                var directory = Path.GetDirectoryName(RememberedUserPath);
                if (!string.IsNullOrEmpty(directory))
                    Directory.CreateDirectory(directory);

                var content =
                    $"{RememberedUserKey}={userName}{Environment.NewLine}" +
                    $"{RememberedPasswordKey}={ProtectPassword(password)}{Environment.NewLine}";
                File.WriteAllText(RememberedUserPath, content);
            }
            else if (File.Exists(RememberedUserPath))
            {
                File.Delete(RememberedUserPath);
            }
        }
        catch
        {
            // Не мешаем входу, если настройку не удалось сохранить.
        }
    }

    /// <summary>Шифрует пароль средствами Windows DPAPI для текущего пользователя.</summary>
    private static string ProtectPassword(string password)
    {
        var bytes = Encoding.UTF8.GetBytes(password);
        var protectedBytes = ProtectedData.Protect(bytes, null, DataProtectionScope.CurrentUser);
        return Convert.ToBase64String(protectedBytes);
    }

    /// <summary>Расшифровывает сохранённый пароль; при ошибке возвращает <c>null</c>.</summary>
    private static string? UnprotectPassword(string value)
    {
        try
        {
            var protectedBytes = Convert.FromBase64String(value);
            var bytes = ProtectedData.Unprotect(protectedBytes, null, DataProtectionScope.CurrentUser);
            return Encoding.UTF8.GetString(bytes);
        }
        catch
        {
            return null;
        }
    }
}

using System.Net.Mail;
using System.Windows;
using System.Windows.Controls;
using TestP.Data;
using TestP.Models;
using TestP.Services;

namespace TestP.Dialogs;

public partial class UserEditorWindow : Window
{
    private readonly TestUser? _editingUser;

    public UserEditorWindow(TestUser? existing)
    {
        InitializeComponent();
        _editingUser = existing;
        Loaded += OnLoaded;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        var isEdit = _editingUser is not null;

        TitleText.Text = isEdit ? "Редактировать Пользователя" : "Создать Пользователя";
        SaveButton.Content = isEdit ? "СОХРАНИТЬ" : "СОЗДАТЬ";
        HintText.Text = isEdit
            ? "Оставьте пароль пустым, чтобы сохранить текущий."
            : "Пароль хранится в виде хеша PBKDF2-SHA256.";

        if (_editingUser is not null)
        {
            UserNameBox.Text = _editingUser.UserName;
            EmailBox.Text = _editingUser.Email;
            FirstNameBox.Text = _editingUser.FirstName ?? string.Empty;
            LastNameBox.Text = _editingUser.LastName ?? string.Empty;
            ActiveToggle.IsChecked = _editingUser.IsActive;
            AdminToggle.IsChecked = _editingUser.Role == "Admin";
        }

        UpdateSaveState();
    }

    private void Required_Changed(object sender, TextChangedEventArgs e) => UpdateSaveState();

    private void UpdateSaveState() =>
        SaveButton.IsEnabled =
            !string.IsNullOrWhiteSpace(UserNameBox.Text) &&
            !string.IsNullOrWhiteSpace(EmailBox.Text);

    private async void Save_Click(object sender, RoutedEventArgs e)
    {
        var userName = UserNameBox.Text.Trim();
        var email = EmailBox.Text.Trim();

        if (userName.Length == 0)
        {
            MessageBox.Show(this, "Укажите имя пользователя.", "Проверка",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (!IsValidEmail(email))
        {
            MessageBox.Show(this, "Укажите корректный адрес почты.", "Проверка",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var password = PasswordBox.Password;
        var confirm = ConfirmPasswordBox.Password;

        if (_editingUser is null && password.Length == 0)
        {
            MessageBox.Show(this, "Укажите пароль для нового пользователя.", "Проверка",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (password.Length > 0 && password != confirm)
        {
            MessageBox.Show(this, "Пароли не совпадают.", "Проверка",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        try
        {
            if (await UsersRepository.UserNameExistsAsync(userName, _editingUser?.Id))
            {
                MessageBox.Show(this, "Пользователь с таким именем уже существует.", "Проверка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var passwordHash = password.Length > 0 ? PasswordHasher.Hash(password) : null;
            var isAdmin = AdminToggle.IsChecked == true;
            var isActive = ActiveToggle.IsChecked == true;

            if (_editingUser is null)
            {
                await UsersRepository.InsertAsync(
                    userName,
                    email,
                    EmptyToNull(FirstNameBox.Text),
                    EmptyToNull(LastNameBox.Text),
                    passwordHash,
                    isActive,
                    isAdmin);
            }
            else
            {
                await UsersRepository.UpdateAsync(
                    _editingUser.Id,
                    userName,
                    email,
                    EmptyToNull(FirstNameBox.Text),
                    EmptyToNull(LastNameBox.Text),
                    passwordHash,
                    isActive,
                    isAdmin);
            }

            DialogResult = true;
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Ошибка сохранения",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private static bool IsValidEmail(string value) =>
        !string.IsNullOrWhiteSpace(value) &&
        MailAddress.TryCreate(value, out _);

    private static string? EmptyToNull(string text) =>
        string.IsNullOrWhiteSpace(text) ? null : text.Trim();

    private void Back_Click(object sender, RoutedEventArgs e) => Close();

    private void Cancel_Click(object sender, RoutedEventArgs e) => Close();
}

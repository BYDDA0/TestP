using System.Windows;
using System.Windows.Controls;
using TestP.Data;
using TestP.Models;

namespace TestP.Dialogs;

/// <summary>Добавление участника в проект с ролью доступа.</summary>
public partial class ProjectMemberEditorWindow : Window
{
    private readonly int _projectId;

    public ProjectMemberEditorWindow(int projectId, IReadOnlyList<TestUser> users)
    {
        InitializeComponent();
        _projectId = projectId;

        UserBox.ItemsSource = users
            .Select(u => new MemberUserOption(u.Id, $"{u.FullName} ({u.UserName})"))
            .ToList();
        RoleBox.ItemsSource = new List<MemberRoleOption>
        {
            new("User", "Пользователь"),
            new("Admin", "Администратор")
        };

        Loaded += OnLoaded;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        RoleBox.SelectedIndex = 0;
        UserBox.Focus();
        UpdateSaveState();
    }

    private void Selection_Changed(object? sender, SelectionChangedEventArgs e) => UpdateSaveState();

    private void UpdateSaveState() =>
        SaveButton.IsEnabled = UserBox.SelectedItem is MemberUserOption &&
                               RoleBox.SelectedItem is MemberRoleOption;

    private async void Save_Click(object sender, RoutedEventArgs e)
    {
        if (UserBox.SelectedItem is not MemberUserOption user ||
            RoleBox.SelectedItem is not MemberRoleOption role)
        {
            MessageBox.Show(this, "Выберите пользователя и роль.", "Проверка",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        try
        {
            await ProjectMembersRepository.AddOrUpdateAsync(_projectId, user.Id, role.Role);
            DialogResult = true;
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Ошибка сохранения",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void Back_Click(object sender, RoutedEventArgs e) => Close();

    private void Cancel_Click(object sender, RoutedEventArgs e) => Close();
}

public sealed record MemberUserOption(int Id, string Display);

public sealed record MemberRoleOption(string Role, string Display);

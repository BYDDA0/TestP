using System.Windows;
using System.Windows.Controls;
using TestP.Data;
using TestP.ViewModels;

namespace TestP.Dialogs;

/// <summary>Создание общего уведомления (доступно администраторам).</summary>
public partial class NotificationEditorWindow : Window
{
    public NotificationEditorWindow()
    {
        InitializeComponent();
        Loaded += OnLoaded;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        MessageInput.Focus();
        UpdateSaveState();
    }

    private void Message_Changed(object sender, TextChangedEventArgs e) => UpdateSaveState();

    private void UpdateSaveState() =>
        SaveButton.IsEnabled = !string.IsNullOrWhiteSpace(MessageInput.Text);

    private async void Save_Click(object sender, RoutedEventArgs e)
    {
        if (!AppState.Instance.IsAdmin)
        {
            MessageBox.Show(this, "Создавать уведомления может только администратор.",
                "Недостаточно прав", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var message = MessageInput.Text.Trim();
        if (message.Length == 0)
        {
            MessageBox.Show(this, "Введите текст уведомления.", "Проверка",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        try
        {
            await NotificationsRepository.InsertAsync(
                message,
                AppState.Instance.CurrentUser?.Id);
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

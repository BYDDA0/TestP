using System.Windows;
using TestP.Data;
using TestP.Models;

namespace TestP.Dialogs;

/// <summary>Создание и редактирование интеграции проекта.</summary>
public partial class IntegrationEditorWindow : Window
{
    private readonly int _projectId;
    private readonly Integration? _editingIntegration;

    public IntegrationEditorWindow(int projectId, Integration? integration)
    {
        InitializeComponent();
        _projectId = projectId;
        _editingIntegration = integration;
        Loaded += OnLoaded;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        var isEdit = _editingIntegration is not null;

        TitleText.Text = isEdit ? "Редактировать Интеграцию" : "Создать Интеграцию";
        SaveButton.Content = isEdit ? "СОХРАНИТЬ" : "СОЗДАТЬ";

        if (_editingIntegration is not null)
        {
            NameBox.Text = _editingIntegration.Name;
            DescriptionBox.Text = _editingIntegration.Description ?? string.Empty;
            UrlBox.Text = _editingIntegration.ServiceUrl;
        }

        UpdateSaveState();
        NameBox.Focus();
        NameBox.CaretIndex = NameBox.Text.Length;
    }

    private void Field_Changed(object? sender, System.Windows.Controls.TextChangedEventArgs e) =>
        UpdateSaveState();

    private void UpdateSaveState() =>
        SaveButton.IsEnabled = !string.IsNullOrWhiteSpace(NameBox.Text) &&
                               !string.IsNullOrWhiteSpace(UrlBox.Text);

    private async void Save_Click(object sender, RoutedEventArgs e)
    {
        var name = NameBox.Text.Trim();
        var url = UrlBox.Text.Trim();

        if (name.Length == 0)
        {
            MessageBox.Show(this, "Укажите имя интеграции.", "Проверка",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            NameBox.Focus();
            return;
        }

        if (url.Length == 0)
        {
            MessageBox.Show(this, "Укажите ссылку сервиса.", "Проверка",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            UrlBox.Focus();
            return;
        }

        var description = string.IsNullOrWhiteSpace(DescriptionBox.Text)
            ? null
            : DescriptionBox.Text.Trim();

        try
        {
            if (_editingIntegration is null)
                await IntegrationsRepository.InsertAsync(_projectId, name, description, url);
            else
                await IntegrationsRepository.UpdateAsync(_editingIntegration.Id, name, description, url);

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

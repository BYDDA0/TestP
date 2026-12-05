using System.Windows;
using Microsoft.Win32;
using TestP.Data;
using TestP.Models;
using TestP.Services;
using TestP.ViewModels;

namespace TestP.Dialogs;

public partial class ProjectEditorWindow : Window
{
    private readonly Project? _editingProject;
    private readonly string? _originalIconPath;
    private string? _pendingIconPath;
    private bool _removeIcon;

    public ProjectEditorWindow(Project? existing)
    {
        InitializeComponent();
        _editingProject = existing;
        _originalIconPath = existing?.IconPath;
        Loaded += OnLoaded;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        var isEdit = _editingProject is not null;

        TitleText.Text = isEdit ? "Редактировать Проект" : "Создать Проект";
        SaveButton.Content = isEdit ? "СОХРАНИТЬ" : "СОЗДАТЬ";

        if (_editingProject is not null)
        {
            NameBox.Text = _editingProject.Name;
            DescriptionEditor.Text = _editingProject.Description ?? string.Empty;
            PrivateToggle.IsChecked = _editingProject.IsPrivate;
            FavoriteToggle.IsChecked = _editingProject.IsFavorite;
        }

        UpdateIconPreview();
        UpdateSaveState();
    }

    private void Name_Changed(object sender, System.Windows.Controls.TextChangedEventArgs e)
    {
        UpdateIconPreview();
        UpdateSaveState();
    }

    private void UpdateIconPreview()
    {
        var name = NameBox.Text.Trim();
        var icon = _editingProject?.IconText;
        if (!string.IsNullOrWhiteSpace(icon) && name.Length == 0)
            IconPreview.Text = icon;
        else if (!string.IsNullOrWhiteSpace(icon) && _editingProject is not null &&
                 string.Equals(name, _editingProject.Name, StringComparison.Ordinal))
            IconPreview.Text = icon;
        else
            IconPreview.Text = name.Length > 0 ? name[..1].ToUpperInvariant() : "?";

        var image = _pendingIconPath is not null
            ? TryLoadImage(_pendingIconPath)
            : _removeIcon ? null : ProjectIconStorage.Load(_originalIconPath);

        IconPreviewBrush.ImageSource = image;
        RemoveIconButton.Visibility =
            _pendingIconPath is not null || (!_removeIcon && !string.IsNullOrEmpty(_originalIconPath))
                ? Visibility.Visible
                : Visibility.Collapsed;
    }

    private static System.Windows.Media.ImageSource? TryLoadImage(string path)
    {
        try
        {
            return ProjectIconStorage.LoadFromFile(path);
        }
        catch
        {
            return null;
        }
    }

    private void UpdateSaveState() =>
        SaveButton.IsEnabled = !string.IsNullOrWhiteSpace(NameBox.Text);

    private void UploadIcon_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Title = "Выберите иконку проекта",
            Filter = "Изображения|*.png;*.jpg;*.jpeg;*.bmp;*.gif;*.tif;*.tiff;*.ico|Все файлы|*.*",
            CheckFileExists = true,
            Multiselect = false
        };

        if (dialog.ShowDialog(this) != true)
            return;

        try
        {
            _ = ProjectIconStorage.LoadFromFile(dialog.FileName);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, $"Не удалось открыть изображение: {ex.Message}", "Иконка проекта",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        _pendingIconPath = dialog.FileName;
        _removeIcon = false;
        UpdateIconPreview();
    }

    private void RemoveIcon_Click(object sender, RoutedEventArgs e)
    {
        _pendingIconPath = null;
        _removeIcon = _originalIconPath is not null;
        UpdateIconPreview();
    }

    private async void Save_Click(object sender, RoutedEventArgs e)
    {
        var name = NameBox.Text.Trim();
        if (name.Length == 0)
        {
            MessageBox.Show(this, "Укажите имя проекта.", "Проверка",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var description = string.IsNullOrWhiteSpace(DescriptionEditor.Text)
            ? null
            : DescriptionEditor.Text.Trim();
        var isPrivate = PrivateToggle.IsChecked == true;
        var isFavorite = FavoriteToggle.IsChecked == true;
        var icon = string.IsNullOrWhiteSpace(_editingProject?.IconText)
            ? name[..1].ToUpperInvariant()
            : _editingProject!.IconText;

        string? savedIconPath = null;

        try
        {
            if (_pendingIconPath is not null)
                savedIconPath = ProjectIconStorage.Save(_pendingIconPath);

            var iconPath = _pendingIconPath is not null
                ? savedIconPath
                : _removeIcon ? null : _originalIconPath;

            if (_editingProject is null)
            {
                await ProjectsRepository.InsertAsync(
                    name,
                    description,
                    isPrivate,
                    isFavorite,
                    icon,
                    iconPath,
                    AppState.Instance.CurrentUser?.Id);
            }
            else
            {
                await ProjectsRepository.UpdateAsync(
                    _editingProject.Id,
                    name,
                    description,
                    isPrivate,
                    isFavorite,
                    icon,
                    iconPath);
            }

            if (!string.Equals(_originalIconPath, iconPath, StringComparison.OrdinalIgnoreCase))
                ProjectIconStorage.Delete(_originalIconPath);

            DialogResult = true;
        }
        catch (Exception ex)
        {
            // Если файл уже скопирован, а запись в БД не удалась — убираем его.
            ProjectIconStorage.Delete(savedIconPath);

            MessageBox.Show(this, ex.Message, "Ошибка сохранения",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void Back_Click(object sender, RoutedEventArgs e) => Close();

    private void Cancel_Click(object sender, RoutedEventArgs e) => Close();
}

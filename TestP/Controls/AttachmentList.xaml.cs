using System.Collections.ObjectModel;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using TestP.Data;
using TestP.Models;
using TestP.Services;
using TestP.ViewModels;

namespace TestP.Controls;

/// <summary>Список вложений сущности: добавление, открытие и удаление файлов.</summary>
public partial class AttachmentList : UserControl
{
    private readonly ObservableCollection<AttachmentListItem> _items = new();
    private readonly HashSet<int> _removedIds = new();
    private string _entityType = string.Empty;
    private int? _entityId;
    private int _loadVersion;

    public AttachmentList()
    {
        InitializeComponent();
        ItemsList.ItemsSource = _items;
        UpdateEmptyState();
    }

    /// <summary>Переключает список на другую сущность. Для новой сущности передайте null.</summary>
    public void Configure(string entityType, int? entityId, string? title = null)
    {
        _entityType = entityType;
        _entityId = entityId;
        _loadVersion++;

        if (!string.IsNullOrWhiteSpace(title))
            TitleText.Text = title;

        _removedIds.Clear();
        _items.Clear();
        UpdateEmptyState();

        if (entityId is int id)
            _ = LoadAsync(id, _loadVersion);
    }

    /// <summary>Сохраняет изменения после того, как сущность получила идентификатор.</summary>
    public async Task PersistAsync(int entityId)
    {
        _entityId = entityId;

        foreach (var id in _removedIds.ToList())
        {
            await AttachmentsRepository.DeleteAsync(id);
            _removedIds.Remove(id);
        }

        foreach (var item in _items.Where(i => i.IsPending).ToList())
        {
            var saved = await AttachmentsRepository.InsertAsync(
                _entityType,
                entityId,
                item.SourcePath!,
                AppState.Instance.CurrentUser?.Id);

            item.Id = saved.Id;
            item.StoredPath = saved.StoredPath;
            item.SourcePath = null;
            item.FileSize = saved.FileSize;
        }
    }

    private async Task LoadAsync(int entityId, int version)
    {
        try
        {
            var attachments = await AttachmentsRepository.GetAsync(_entityType, entityId);
            if (version != _loadVersion || _entityId != entityId)
                return;

            _items.Clear();
            foreach (var attachment in attachments)
            {
                _items.Add(new AttachmentListItem
                {
                    Id = attachment.Id,
                    FileName = attachment.FileName,
                    StoredPath = attachment.StoredPath,
                    FileSize = attachment.FileSize
                });
            }

            UpdateEmptyState();
        }
        catch (Exception ex)
        {
            MessageBox.Show(Window.GetWindow(this),
                $"Не удалось загрузить вложения: {ex.Message}",
                "Вложения", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void Add_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Title = "Прикрепить файлы",
            Filter = "Все файлы (*.*)|*.*",
            Multiselect = true,
            CheckFileExists = true
        };

        if (dialog.ShowDialog(Window.GetWindow(this)) != true)
            return;

        foreach (var path in dialog.FileNames)
        {
            try
            {
                var info = new FileInfo(path);
                _items.Add(new AttachmentListItem
                {
                    FileName = Path.GetFileName(path),
                    SourcePath = path,
                    FileSize = info.Length
                });
            }
            catch (IOException ex)
            {
                MessageBox.Show(Window.GetWindow(this),
                    $"Не удалось прочитать файл «{Path.GetFileName(path)}»: {ex.Message}",
                    "Вложения", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        UpdateEmptyState();
    }

    private void Open_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement { DataContext: AttachmentListItem item })
            return;

        try
        {
            AttachmentStorage.Open(item.SourcePath ?? item.StoredPath ?? string.Empty);
        }
        catch (Exception ex)
        {
            MessageBox.Show(Window.GetWindow(this), ex.Message,
                "Не удалось открыть вложение", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void Remove_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement { DataContext: AttachmentListItem item })
            return;

        if (item.Id > 0)
            _removedIds.Add(item.Id);

        _items.Remove(item);
        UpdateEmptyState();
    }

    private void UpdateEmptyState()
    {
        var empty = _items.Count == 0;
        EmptyText.Visibility = empty ? Visibility.Visible : Visibility.Collapsed;
        ItemsScroll.Visibility = empty ? Visibility.Collapsed : Visibility.Visible;
    }
}

public sealed class AttachmentListItem
{
    public int Id { get; set; }
    public string FileName { get; set; } = string.Empty;
    public string? StoredPath { get; set; }
    public string? SourcePath { get; set; }
    public long FileSize { get; set; }

    public bool IsPending => !string.IsNullOrWhiteSpace(SourcePath);

    public string SizeDisplay => FileSize switch
    {
        < 1024 => $"{FileSize} Б",
        < 1024 * 1024 => $"{FileSize / 1024.0:0.#} КБ",
        _ => $"{FileSize / (1024.0 * 1024.0):0.#} МБ"
    };
}

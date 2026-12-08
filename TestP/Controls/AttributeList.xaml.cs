using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;
using TestP.Data;
using TestP.Models;

namespace TestP.Controls;

/// <summary>Список пользовательских атрибутов сущности.</summary>
public partial class AttributeList : UserControl
{
    private readonly ObservableCollection<AttributeItem> _items = new();
    private string _entityType = string.Empty;
    private int? _entityId;
    private int _loadVersion;

    public AttributeList()
    {
        InitializeComponent();
        ItemsList.ItemsSource = _items;
        UpdateEmptyState();
    }

    /// <summary>Переключает список на другую сущность. Для новой сущности передайте null.</summary>
    public void Configure(string entityType, int? entityId)
    {
        _entityType = entityType;
        _entityId = entityId;
        _loadVersion++;

        _items.Clear();
        UpdateEmptyState();

        if (entityId is int id)
            _ = LoadAsync(id, _loadVersion);
    }

    /// <summary>Проверяет заполнение перед сохранением. Возвращает текст ошибки или null.</summary>
    public string? Validate()
    {
        var named = _items.Where(i => !i.IsBlank).ToList();

        if (named.Any(i => string.IsNullOrWhiteSpace(i.Name)))
            return "Укажите имя каждого атрибута или удалите пустые строки.";

        var duplicate = named
            .GroupBy(i => i.Name.Trim(), StringComparer.OrdinalIgnoreCase)
            .FirstOrDefault(g => g.Count() > 1);

        return duplicate is null
            ? null
            : $"Атрибут «{duplicate.Key}» указан несколько раз.";
    }

    /// <summary>Сохраняет атрибуты после того, как сущность получила идентификатор.</summary>
    public async Task PersistAsync(int entityId)
    {
        _entityId = entityId;

        var attributes = _items
            .Where(i => !string.IsNullOrWhiteSpace(i.Name))
            .Select(i => new CustomAttribute
            {
                EntityType = _entityType,
                EntityId = entityId,
                Name = i.Name.Trim(),
                Value = string.IsNullOrEmpty(i.Value) ? null : i.Value
            })
            .ToList();

        await CustomAttributesRepository.SaveAsync(_entityType, entityId, attributes);
    }

    private async Task LoadAsync(int entityId, int version)
    {
        try
        {
            var attributes = await CustomAttributesRepository.GetAsync(_entityType, entityId);
            if (version != _loadVersion || _entityId != entityId)
                return;

            _items.Clear();
            foreach (var attribute in attributes)
            {
                _items.Add(new AttributeItem
                {
                    Id = attribute.Id,
                    Name = attribute.Name,
                    Value = attribute.Value ?? string.Empty
                });
            }

            UpdateEmptyState();
        }
        catch (Exception ex)
        {
            MessageBox.Show(Window.GetWindow(this),
                $"Не удалось загрузить атрибуты: {ex.Message}",
                "Атрибуты", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void Add_Click(object sender, RoutedEventArgs e)
    {
        _items.Add(new AttributeItem());
        UpdateEmptyState();
    }

    private void Remove_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { DataContext: AttributeItem item })
            _items.Remove(item);

        UpdateEmptyState();
    }

    private void UpdateEmptyState() =>
        EmptyText.Visibility = _items.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
}

/// <summary>Атрибут в редакторе: имя и значение.</summary>
public sealed class AttributeItem : INotifyPropertyChanged
{
    private string _name = string.Empty;
    private string _value = string.Empty;

    public int Id { get; set; }

    public string Name
    {
        get => _name;
        set
        {
            if (_name == value)
                return;

            _name = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(IsBlank));
        }
    }

    public string Value
    {
        get => _value;
        set
        {
            if (_value == value)
                return;

            _value = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(IsBlank));
        }
    }

    public bool IsBlank =>
        string.IsNullOrWhiteSpace(Name) && string.IsNullOrWhiteSpace(Value);

    public event PropertyChangedEventHandler? PropertyChanged;

    private void OnPropertyChanged([CallerMemberName] string? name = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}

using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Microsoft.Win32;
using TestP.Services;

namespace TestP.Controls;

/// <summary>Редактируемый шаг тест-кейса в режиме «Шаги».</summary>
public partial class StepEditorCard : UserControl
{
    private string? _attachmentName;
    private string? _storedPath;
    private string? _pendingSourcePath;

    public StepEditorCard()
    {
        InitializeComponent();
        UpdateAttachmentUi();
    }

    public event EventHandler? RemoveRequested;

    public string Title
    {
        get => TitleBox.Text.Trim();
        set => TitleBox.Text = value ?? string.Empty;
    }

    public string Scenario
    {
        get => ScenarioEditor.Text;
        set => ScenarioEditor.Text = value ?? string.Empty;
    }

    public string ExpectedResult
    {
        get => ExpectedEditor.Text;
        set => ExpectedEditor.Text = value ?? string.Empty;
    }

    public string? AttachmentName => _attachmentName;

    public string? AttachmentPath => _storedPath;

    public string? PendingAttachmentSource => _pendingSourcePath;

    public bool HasAttachment =>
        !string.IsNullOrWhiteSpace(_attachmentName) ||
        !string.IsNullOrWhiteSpace(_storedPath) ||
        !string.IsNullOrWhiteSpace(_pendingSourcePath);

    public bool IsExpanded { get; private set; } = true;

    public bool IsFilled =>
        !string.IsNullOrWhiteSpace(Title) ||
        !string.IsNullOrWhiteSpace(Scenario) ||
        !string.IsNullOrWhiteSpace(ExpectedResult);

    public void SetAttachment(string? name, string? storedPath)
    {
        _attachmentName = string.IsNullOrWhiteSpace(name) ? null : name;
        _storedPath = string.IsNullOrWhiteSpace(storedPath) ? null : storedPath;
        _pendingSourcePath = null;
        UpdateAttachmentUi();
    }

    public void SetNumber(int number) => NumberText.Text = number.ToString();

    public void SetExpanded(bool expanded)
    {
        IsExpanded = expanded;
        BodyPanel.Visibility = expanded ? Visibility.Visible : Visibility.Collapsed;
        CollapseButton.Content = expanded ? "▾" : "▸";
        CollapseButton.ToolTip = expanded ? "Свернуть шаг" : "Развернуть шаг";
    }

    private void Collapse_Click(object sender, RoutedEventArgs e) => SetExpanded(!IsExpanded);

    private void Remove_Click(object sender, RoutedEventArgs e) =>
        RemoveRequested?.Invoke(this, EventArgs.Empty);

    private void Attachment_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Title = "Прикрепить файл к шагу",
            Filter = "Все файлы (*.*)|*.*",
            Multiselect = false,
            CheckFileExists = true
        };

        if (dialog.ShowDialog(Window.GetWindow(this)) != true)
            return;

        _pendingSourcePath = dialog.FileName;
        _storedPath = null;
        _attachmentName = Path.GetFileName(dialog.FileName);
        UpdateAttachmentUi();
    }

    private void AttachmentText_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (!HasAttachment)
            return;

        try
        {
            AttachmentStorage.Open(_pendingSourcePath ?? _storedPath ?? string.Empty);
        }
        catch (Exception ex)
        {
            MessageBox.Show(Window.GetWindow(this), ex.Message,
                "Не удалось открыть вложение", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void ClearAttachment_Click(object sender, RoutedEventArgs e)
    {
        _attachmentName = null;
        _storedPath = null;
        _pendingSourcePath = null;
        UpdateAttachmentUi();
    }

    private void UpdateAttachmentUi()
    {
        var hasAttachment = HasAttachment;

        AttachmentText.Text = hasAttachment ? _attachmentName : "Файл не выбран";
        AttachmentText.ToolTip = hasAttachment ? _attachmentName : null;
        AttachmentText.Cursor = hasAttachment ? Cursors.Hand : Cursors.Arrow;
        AttachmentText.TextDecorations = hasAttachment ? TextDecorations.Underline : null;
        AttachmentText.Foreground = (TryFindResource(
            hasAttachment ? "AccentKey" : "SecondaryTextKey") as Brush)
            ?? AttachmentText.Foreground;

        ClearAttachmentButton.Visibility = hasAttachment ? Visibility.Visible : Visibility.Collapsed;
    }
}

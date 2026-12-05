using System.Windows;
using System.Windows.Controls;

namespace TestP.Controls;

public partial class MarkdownEditor : UserControl
{
    public MarkdownEditor()
    {
        InitializeComponent();
    }

    public string Text
    {
        get => EditorBox.Text;
        set => EditorBox.Text = value ?? string.Empty;
    }

    public void FocusEditor() => EditorBox.Focus();

    private void WrapSelection(string prefix, string suffix)
    {
        var start = EditorBox.SelectionStart;
        var length = EditorBox.SelectionLength;
        var selected = EditorBox.SelectedText;

        EditorBox.SelectedText = prefix + selected + suffix;
        EditorBox.SelectionStart = start + prefix.Length;
        EditorBox.SelectionLength = length;
        EditorBox.Focus();
    }

    private void InsertLinePrefix(string prefix)
    {
        var caret = EditorBox.CaretIndex;
        var lineIndex = EditorBox.GetLineIndexFromCharacterIndex(caret);
        if (lineIndex < 0)
            return;

        var lineStart = EditorBox.GetCharacterIndexFromLineIndex(lineIndex);
        EditorBox.Select(lineStart, 0);
        EditorBox.SelectedText = prefix;
        EditorBox.CaretIndex = caret + prefix.Length;
        EditorBox.Focus();
    }

    private void Bold_Click(object sender, RoutedEventArgs e) => WrapSelection("**", "**");

    private void Italic_Click(object sender, RoutedEventArgs e) => WrapSelection("*", "*");

    private void Strike_Click(object sender, RoutedEventArgs e) => WrapSelection("~~", "~~");

    private void Heading_Click(object sender, RoutedEventArgs e) => InsertLinePrefix("## ");

    private void Bullet_Click(object sender, RoutedEventArgs e) => InsertLinePrefix("- ");

    private void Number_Click(object sender, RoutedEventArgs e) => InsertLinePrefix("1. ");

    private void Code_Click(object sender, RoutedEventArgs e) => WrapSelection("`", "`");

    private void Link_Click(object sender, RoutedEventArgs e)
    {
        var selected = string.IsNullOrEmpty(EditorBox.SelectedText) ? "текст" : EditorBox.SelectedText;
        EditorBox.SelectedText = $"[{selected}](url)";
        EditorBox.Focus();
    }

    private void Undo_Click(object sender, RoutedEventArgs e)
    {
        if (EditorBox.CanUndo)
            EditorBox.Undo();
        EditorBox.Focus();
    }

    private void Redo_Click(object sender, RoutedEventArgs e)
    {
        if (EditorBox.CanRedo)
            EditorBox.Redo();
        EditorBox.Focus();
    }
}

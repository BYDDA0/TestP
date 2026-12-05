using System.Windows;

namespace TestP.Services;

/// <summary>Переключение палитры приложения (светлая / тёмная).</summary>
public static class ThemeManager
{
    public const string Light = "Light";
    public const string Dark = "Dark";

    /// <summary>Тема, применённая в данный момент.</summary>
    public static string Current { get; private set; } = Light;

    public static void Apply(string? theme)
    {
        var app = Application.Current;
        Current = theme == Dark ? Dark : Light;
        if (app is null)
            return;

        var dictionaries = app.Resources.MergedDictionaries;
        for (var i = dictionaries.Count - 1; i >= 0; i--)
        {
            var source = dictionaries[i].Source?.OriginalString ?? string.Empty;
            if (source.Contains("Brushes.xaml", StringComparison.OrdinalIgnoreCase))
                dictionaries.RemoveAt(i);
        }

        var file = theme == Dark ? "DarkBrushes.xaml" : "LightBrushes.xaml";
        dictionaries.Insert(0, new ResourceDictionary
        {
            Source = new Uri($"Themes/{file}", UriKind.Relative)
        });
    }
}

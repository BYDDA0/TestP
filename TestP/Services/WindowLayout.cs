using System.Windows;

namespace TestP.Services;

/// <summary>
/// Держит модальные окна в пределах рабочей области экрана.
/// Нужно, когда главное окно привязано к половине экрана: диалог,
/// отцентрованный по такому окну, иначе уезжает за край монитора.
/// </summary>
public static class WindowLayout
{
    public static void FitToWorkArea(Window window)
    {
        var area = SystemParameters.WorkArea;

        window.SourceInitialized += (_, _) => ClampSize(window, area);
        window.Loaded += (_, _) =>
        {
            ClampSize(window, SystemParameters.WorkArea);
            ClampPosition(window, SystemParameters.WorkArea);
        };
    }

    private static void ClampSize(Window window, Rect area)
    {
        if (area.Width <= 0 || area.Height <= 0)
            return;

        window.MaxWidth = area.Width;
        window.MaxHeight = area.Height;

        if (window.MinWidth > area.Width)
            window.MinWidth = area.Width;
        if (window.MinHeight > area.Height)
            window.MinHeight = area.Height;
        if (window.Width > area.Width)
            window.Width = area.Width;
        if (window.Height > area.Height)
            window.Height = area.Height;
    }

    private static void ClampPosition(Window window, Rect area)
    {
        if (area.Width <= 0 || area.Height <= 0)
            return;

        var width = window.ActualWidth > 0 ? window.ActualWidth : window.Width;
        var height = window.ActualHeight > 0 ? window.ActualHeight : window.Height;

        var left = window.Left;
        var top = window.Top;

        if (left + width > area.Right)
            left = area.Right - width;
        if (top + height > area.Bottom)
            top = area.Bottom - height;
        if (left < area.Left)
            left = area.Left;
        if (top < area.Top)
            top = area.Top;

        window.Left = left;
        window.Top = top;
    }
}

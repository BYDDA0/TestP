using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace TestP.Services;

/// <summary>Хранилище иконок проектов (локальные файлы рядом с вложениями).</summary>
public static class ProjectIconStorage
{
    private static readonly string[] AllowedExtensions =
    {
        ".png", ".jpg", ".jpeg", ".bmp", ".gif", ".tif", ".tiff", ".ico"
    };

    public static string RootDirectory => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "TestP",
        "Icons",
        "Projects");

    /// <summary>Проверяет изображение и копирует его в хранилище. Возвращает относительный путь.</summary>
    public static string Save(string sourcePath)
    {
        if (!File.Exists(sourcePath))
            throw new FileNotFoundException("Выбранный файл не найден.", sourcePath);

        var extension = Path.GetExtension(sourcePath).ToLowerInvariant();
        if (!AllowedExtensions.Contains(extension))
            throw new InvalidOperationException(
                "Поддерживаются изображения PNG, JPEG, BMP, GIF, TIFF и ICO.");

        // Проверяем, что файл действительно читается как изображение.
        _ = LoadFromFile(sourcePath);

        Directory.CreateDirectory(RootDirectory);

        var fileName = $"{Guid.NewGuid():N}{extension}";
        var destination = Path.Combine(RootDirectory, fileName);
        File.Copy(sourcePath, destination, overwrite: false);

        return fileName;
    }

    /// <summary>Возвращает полный путь к иконке по относительному пути из БД.</summary>
    public static string GetFullPath(string storedPath) =>
        Path.Combine(RootDirectory, storedPath);

    /// <summary>Загружает иконку для отображения; при ошибке возвращает <c>null</c>.</summary>
    public static ImageSource? Load(string? storedPath)
    {
        if (string.IsNullOrWhiteSpace(storedPath))
            return null;

        try
        {
            var fullPath = GetFullPath(storedPath);
            return File.Exists(fullPath) ? LoadFromFile(fullPath) : null;
        }
        catch
        {
            return null;
        }
    }

    /// <summary>Читает изображение целиком в память, чтобы не блокировать файл.</summary>
    public static ImageSource LoadFromFile(string path)
    {
        var bitmap = new BitmapImage();
        bitmap.BeginInit();
        bitmap.UriSource = new Uri(Path.GetFullPath(path), UriKind.Absolute);
        bitmap.CacheOption = BitmapCacheOption.OnLoad;
        bitmap.CreateOptions = BitmapCreateOptions.IgnoreImageCache;
        bitmap.DecodePixelWidth = 256;
        bitmap.EndInit();
        bitmap.Freeze();
        return bitmap;
    }

    /// <summary>Удаляет файл иконки, не выходя за пределы хранилища.</summary>
    public static void Delete(string? storedPath)
    {
        if (string.IsNullOrWhiteSpace(storedPath))
            return;

        try
        {
            var fullPath = Path.GetFullPath(GetFullPath(storedPath));
            var root = Path.GetFullPath(RootDirectory);
            if (!fullPath.StartsWith(root, StringComparison.OrdinalIgnoreCase))
                return;

            if (File.Exists(fullPath))
                File.Delete(fullPath);
        }
        catch (IOException)
        {
            // Файл может быть занят другой программой — не мешаем сохранению.
        }
        catch (UnauthorizedAccessException)
        {
            // Нет доступа к файлу — запись в БД всё равно можно обновить.
        }
    }
}

using System.Diagnostics;
using System.IO;

namespace TestP.Services;

/// <summary>Копирование вложений в локальное хранилище и открытие файлов.</summary>
public static class AttachmentStorage
{
    public static string RootDirectory => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "TestP",
        "Attachments");

    public static StoredAttachment CopyToStorage(string entityType, int entityId, string sourcePath)
    {
        if (!File.Exists(sourcePath))
            throw new FileNotFoundException("Выбранный файл не найден.", sourcePath);

        var safeEntityType = MakeSafeName(entityType);
        var directory = Path.Combine(RootDirectory, safeEntityType, entityId.ToString());
        Directory.CreateDirectory(directory);

        var originalName = Path.GetFileName(sourcePath);
        var safeName = MakeSafeName(originalName);
        var uniqueName = $"{DateTime.Now:yyyyMMdd_HHmmss}_{Guid.NewGuid():N}_{safeName}";
        var destination = Path.Combine(directory, uniqueName);

        File.Copy(sourcePath, destination, overwrite: false);

        return new StoredAttachment(
            originalName,
            Path.GetRelativePath(RootDirectory, destination),
            new FileInfo(destination).Length);
    }

    public static string GetFullPath(string storedPath)
    {
        if (Path.IsPathRooted(storedPath))
            return storedPath;

        return Path.Combine(RootDirectory, storedPath);
    }

    public static void Open(string storedPath)
    {
        var fullPath = GetFullPath(storedPath);
        if (!File.Exists(fullPath))
            throw new FileNotFoundException("Файл вложения не найден. Возможно, он был удалён.", fullPath);

        Process.Start(new ProcessStartInfo(fullPath) { UseShellExecute = true });
    }

    public static void Delete(string storedPath)
    {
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
            // Файл может быть открыт в другой программе — не мешаем сохранению.
        }
        catch (UnauthorizedAccessException)
        {
            // Нет доступа к файлу — запись в БД всё равно можно удалить.
        }
    }

    private static string MakeSafeName(string name)
    {
        var invalid = Path.GetInvalidFileNameChars();
        var chars = name.Select(c => invalid.Contains(c) ? '_' : c).ToArray();
        var result = new string(chars).Trim();
        if (result.Length == 0)
            result = "file";

        if (result.Length > 120)
        {
            var extension = Path.GetExtension(result);
            var baseName = Path.GetFileNameWithoutExtension(result);
            result = baseName[..Math.Min(baseName.Length, 100)] + extension;
        }

        return result;
    }
}

public sealed record StoredAttachment(string FileName, string RelativePath, long FileSize);

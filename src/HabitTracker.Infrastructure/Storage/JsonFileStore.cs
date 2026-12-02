using System.Text;
using HabitTracker.Domain.Exceptions;

namespace HabitTracker.Infrastructure.Storage;

/// <summary>
/// Низькорівнева робота з файлами: читання тексту, атомарний запис і відокремлення пошкоджених файлів.
/// Усі збої вводу-виводу перетворюються на <see cref="StorageException"/> зі зрозумілим текстом.
/// Методи віртуальні, щоб тести могли імітувати збої запису.
/// </summary>
public class JsonFileStore
{
    private readonly TimeProvider _time;

    /// <summary>Створює сховище файлів.</summary>
    /// <param name="timeProvider">Джерело часу для імен пошкоджених файлів (за замовчуванням системний).</param>
    public JsonFileStore(TimeProvider? timeProvider = null)
    {
        _time = timeProvider ?? TimeProvider.System;
    }

    /// <summary>Читає весь текст файлу; повертає <c>null</c>, якщо файлу немає.</summary>
    /// <exception cref="StorageException">Файл існує, але його не вдалося прочитати.</exception>
    public virtual async Task<string?> ReadAllTextAsync(string path)
    {
        if (!File.Exists(path))
        {
            return null;
        }

        try
        {
            return await File.ReadAllTextAsync(path, Encoding.UTF8);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            throw new StorageException($"Не вдалося прочитати файл «{Path.GetFileName(path)}».", path, ex);
        }
    }

    /// <summary>
    /// Записує текст атомарно: спершу у тимчасовий файл, потім заміна основного.
    /// Якщо запис перервано, основний файл лишається без змін.
    /// </summary>
    /// <exception cref="StorageException">Не вдалося створити папку або записати файл.</exception>
    public virtual async Task WriteAtomicAsync(string path, string content)
    {
        string temporaryPath = path + ".tmp";
        try
        {
            string? directory = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
            }

            await File.WriteAllTextAsync(temporaryPath, content, new UTF8Encoding(false));

            if (File.Exists(path))
            {
                File.Replace(temporaryPath, path, destinationBackupFileName: null);
            }
            else
            {
                File.Move(temporaryPath, path);
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            TryDelete(temporaryPath);
            throw new StorageException($"Не вдалося зберегти файл «{Path.GetFileName(path)}».", path, ex);
        }
    }

    /// <summary>
    /// Перейменовує пошкоджений файл на <c>*.corrupt-&lt;мітка&gt;</c>, щоб наступний запуск почав із чистого аркуша,
    /// а дані можна було оглянути вручну. Повертає новий шлях або <c>null</c>, якщо перейменувати не вдалося.
    /// </summary>
    public virtual string? QuarantineCorruptFile(string path)
    {
        string stamp = _time.GetLocalNow().ToString("yyyyMMdd-HHmmss", System.Globalization.CultureInfo.InvariantCulture);
        string target = $"{path}.corrupt-{stamp}";
        int suffix = 1;
        while (File.Exists(target))
        {
            target = $"{path}.corrupt-{stamp}-{suffix++}";
        }

        try
        {
            File.Move(path, target);
            return target;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            System.Diagnostics.Debug.WriteLine($"Не вдалося перейменувати пошкоджений файл {path}: {ex.Message}");
            return null;
        }
    }

    private static void TryDelete(string path)
    {
        try
        {
            File.Delete(path);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            System.Diagnostics.Debug.WriteLine($"Не вдалося видалити тимчасовий файл {path}: {ex.Message}");
        }
    }
}

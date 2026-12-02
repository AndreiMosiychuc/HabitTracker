namespace HabitTracker.Application.Abstractions;

/// <summary>Резервне копіювання та відновлення даних.</summary>
public interface IBackupService
{
    /// <summary>Створює резервну копію всіх файлів даних і повертає шлях до її папки.</summary>
    /// <exception cref="Domain.Exceptions.StorageException">Папку не вдалося створити або файли не вдалося скопіювати.</exception>
    Task<string> CreateBackupAsync();

    /// <summary>
    /// Відновлює дані з резервної копії. Копія спершу перевіряється; якщо вона пошкоджена,
    /// поточні дані лишаються без змін.
    /// </summary>
    /// <param name="backupPath">Шлях до папки резервної копії.</param>
    /// <exception cref="Domain.Exceptions.StorageException">Копія пошкоджена, неповна або недоступна.</exception>
    Task RestoreAsync(string backupPath);

    /// <summary>Повертає шляхи до наявних резервних копій від найновішої до найстарішої.</summary>
    IReadOnlyList<string> GetBackups();
}

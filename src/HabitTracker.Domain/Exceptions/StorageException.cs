namespace HabitTracker.Domain.Exceptions;

/// <summary>Виняток помилки читання або запису сховища (пошкоджений файл, недоступна папка тощо).</summary>
public class StorageException : DomainException
{
    /// <summary>Створює виняток сховища.</summary>
    /// <param name="message">Повідомлення про помилку.</param>
    /// <param name="path">Шлях до файлу, з яким виникла проблема (необов'язково).</param>
    /// <param name="innerException">Первинна причина помилки (необов'язково).</param>
    public StorageException(string message, string? path = null, Exception? innerException = null)
        : base(message, innerException)
    {
        Path = path;
    }

    /// <summary>Шлях до файлу, з яким виникла проблема.</summary>
    public string? Path { get; }
}

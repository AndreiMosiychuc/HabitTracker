namespace HabitTracker.Domain.Exceptions;

/// <summary>
/// Базовий виняток порушення правил предметної області.
/// Інтерфейс користувача перехоплює його нащадків і показує зрозуміле повідомлення.
/// </summary>
public class DomainException : Exception
{
    /// <summary>Створює виняток з повідомленням, придатним для показу користувачу.</summary>
    /// <param name="message">Повідомлення про помилку.</param>
    /// <param name="innerException">Первинна причина помилки (необов'язково).</param>
    public DomainException(string message, Exception? innerException = null)
        : base(message, innerException)
    {
    }
}

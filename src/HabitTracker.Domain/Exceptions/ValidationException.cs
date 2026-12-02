namespace HabitTracker.Domain.Exceptions;

/// <summary>Виняток некоректних вхідних даних: містить ім'я поля, яке не пройшло перевірку.</summary>
public class ValidationException : DomainException
{
    /// <summary>Створює виняток валідації.</summary>
    /// <param name="propertyName">Ім'я властивості або параметра з некоректним значенням.</param>
    /// <param name="message">Повідомлення про помилку.</param>
    public ValidationException(string propertyName, string message)
        : base(message)
    {
        PropertyName = propertyName;
    }

    /// <summary>Ім'я властивості або параметра з некоректним значенням.</summary>
    public string PropertyName { get; }
}

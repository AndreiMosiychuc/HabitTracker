namespace HabitTracker.Domain.Exceptions;

/// <summary>Виняток відсутнього об'єкта за ідентифікатором.</summary>
public class NotFoundException : DomainException
{
    /// <summary>Створює виняток відсутнього об'єкта.</summary>
    /// <param name="entityName">Назва типу об'єкта для повідомлення (наприклад, «Звичку»).</param>
    /// <param name="id">Ідентифікатор, якого не знайдено.</param>
    public NotFoundException(string entityName, Guid id)
        : base($"{entityName} не знайдено.")
    {
        EntityName = entityName;
        Id = id;
    }

    /// <summary>Назва типу об'єкта.</summary>
    public string EntityName { get; }

    /// <summary>Ідентифікатор, якого не знайдено.</summary>
    public Guid Id { get; }
}

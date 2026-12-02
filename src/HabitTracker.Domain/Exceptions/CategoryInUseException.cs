namespace HabitTracker.Domain.Exceptions;

/// <summary>Виняток спроби видалити категорію, до якої прив'язано звички.</summary>
public class CategoryInUseException : DomainException
{
    /// <summary>Створює виняток використовуваної категорії.</summary>
    /// <param name="categoryId">Ідентифікатор категорії.</param>
    /// <param name="habitCount">Кількість звичок, що використовують категорію.</param>
    public CategoryInUseException(Guid categoryId, int habitCount)
        : base($"Категорію не можна видалити: до неї прив'язано звичок — {habitCount}.")
    {
        CategoryId = categoryId;
        HabitCount = habitCount;
    }

    /// <summary>Ідентифікатор категорії.</summary>
    public Guid CategoryId { get; }

    /// <summary>Кількість звичок, що використовують категорію.</summary>
    public int HabitCount { get; }
}

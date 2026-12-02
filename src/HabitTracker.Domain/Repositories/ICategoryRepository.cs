using HabitTracker.Domain.Entities;

namespace HabitTracker.Domain.Repositories;

/// <summary>Сховище категорій.</summary>
public interface ICategoryRepository : IRepository<Category>
{
    /// <summary>Шукає категорію за назвою без урахування регістру; повертає <c>null</c>, якщо її немає.</summary>
    Category? FindByName(string name);
}

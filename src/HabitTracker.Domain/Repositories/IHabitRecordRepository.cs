using HabitTracker.Domain.Entities;

namespace HabitTracker.Domain.Repositories;

/// <summary>Сховище записів виконання. Пара (звичка, дата) унікальна.</summary>
public interface IHabitRecordRepository : IRepository<HabitRecord>
{
    /// <summary>Чи існує запис виконання звички за дату.</summary>
    bool Exists(Guid habitId, DateOnly date);

    /// <summary>Усі записи однієї звички.</summary>
    IReadOnlyList<HabitRecord> GetByHabit(Guid habitId);

    /// <summary>Усі записи за одну дату (для всіх звичок).</summary>
    IReadOnlyList<HabitRecord> GetByDate(DateOnly date);

    /// <summary>Видаляє всі записи звички; повертає кількість видалених.</summary>
    Task<int> RemoveByHabitAsync(Guid habitId);

    /// <summary>Видаляє запис звички за дату (скасування відмітки); повертає <c>false</c>, якщо запису не було.</summary>
    Task<bool> RemoveAsync(Guid habitId, DateOnly date);
}

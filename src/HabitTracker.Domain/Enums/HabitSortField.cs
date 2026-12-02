namespace HabitTracker.Domain.Enums;

/// <summary>Поле, за яким сортується список звичок.</summary>
public enum HabitSortField
{
    /// <summary>За назвою.</summary>
    Name = 0,

    /// <summary>За датою створення.</summary>
    CreatedAt = 1,

    /// <summary>За поточною серією виконання.</summary>
    CurrentStreak = 2,

    /// <summary>За найдовшою серією виконання.</summary>
    BestStreak = 3,

    /// <summary>За відсотком виконання.</summary>
    CompletionRate = 4
}

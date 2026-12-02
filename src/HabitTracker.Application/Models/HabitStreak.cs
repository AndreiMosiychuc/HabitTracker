namespace HabitTracker.Application.Models;

/// <summary>Серії виконання звички. Обчислюється й ніколи не зберігається.</summary>
/// <param name="Current">Поточна серія: запланованих днів поспіль без пропуску.</param>
/// <param name="Longest">Найдовша серія за всю історію.</param>
/// <param name="LongestStart">Перший день найдовшої серії (<c>null</c>, якщо серій не було).</param>
/// <param name="LongestEnd">Останній день найдовшої серії (<c>null</c>, якщо серій не було).</param>
public sealed record HabitStreak(int Current, int Longest, DateOnly? LongestStart, DateOnly? LongestEnd)
{
    /// <summary>Порожній результат: жодної відмітки.</summary>
    public static HabitStreak None { get; } = new(0, 0, null, null);
}

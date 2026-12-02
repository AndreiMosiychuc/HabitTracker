using HabitTracker.Domain.Common;

namespace HabitTracker.Domain.Scheduling;

/// <summary>
/// Абстрактний розклад звички: визначає, у які дні звичку заплановано.
/// Решта коду працює лише з цим типом і не знає, який саме розклад використано (поліморфізм).
/// Нащадки — незмінні й порівнюються за вмістом.
/// </summary>
public abstract class HabitSchedule : IEquatable<HabitSchedule>
{
    /// <summary>Короткий опис розкладу для інтерфейсу, наприклад «Щодня» або «Пн, Ср, Пт».</summary>
    public abstract string Description { get; }

    /// <summary>
    /// Чи запланована звичка на указану дату (без урахування дати початку звички).
    /// Реалізації мають бути чистими функціями: без винятків і побічних ефектів.
    /// </summary>
    public abstract bool IsScheduledOn(DateOnly date);

    /// <summary>Усі заплановані дати в указаному діапазоні.</summary>
    public virtual IEnumerable<DateOnly> GetScheduledDates(DateRange range) =>
        range.Days.Where(IsScheduledOn);

    /// <inheritdoc />
    public abstract bool Equals(HabitSchedule? other);

    /// <inheritdoc />
    public override bool Equals(object? obj) => Equals(obj as HabitSchedule);

    /// <inheritdoc />
    public abstract override int GetHashCode();

    /// <inheritdoc />
    public override string ToString() => Description;
}

using System.Collections.Frozen;
using HabitTracker.Domain.Exceptions;

namespace HabitTracker.Domain.Scheduling;

/// <summary>
/// Розклад за вибраними днями тижня, наприклад понеділок, середа, п'ятниця.
/// Набір днів незмінний: після створення його не можна змінити ззовні.
/// </summary>
public sealed class SelectedDaysSchedule : HabitSchedule
{
    private readonly FrozenSet<DayOfWeek> _days;

    /// <summary>Створює розклад за вибраними днями тижня.</summary>
    /// <param name="days">Дні тижня (дублікати зливаються). Має бути вибрано принаймні один день.</param>
    /// <exception cref="ValidationException">Набір порожній, відсутній або містить недопустиме значення.</exception>
    public SelectedDaysSchedule(IEnumerable<DayOfWeek> days)
    {
        if (days is null)
        {
            throw new ValidationException(nameof(days), "Дні розкладу не вказано.");
        }

        List<DayOfWeek> distinct = days.Distinct().ToList();
        if (distinct.Count == 0)
        {
            throw new ValidationException(nameof(days), "Потрібно вибрати принаймні один день тижня.");
        }

        if (distinct.Any(day => !Enum.IsDefined(day)))
        {
            throw new ValidationException(nameof(days), "Розклад містить недопустимий день тижня.");
        }

        _days = distinct.ToFrozenSet();
    }

    /// <summary>Вибрані дні тижня (лише для читання).</summary>
    public IReadOnlySet<DayOfWeek> Days => _days;

    /// <inheritdoc />
    public override string Description =>
        string.Join(", ", _days.OrderBy(OrderFromMonday).Select(ShortName));

    /// <inheritdoc />
    public override bool IsScheduledOn(DateOnly date) => _days.Contains(date.DayOfWeek);

    /// <inheritdoc />
    public override bool Equals(HabitSchedule? other) =>
        other is SelectedDaysSchedule selected && _days.SetEquals(selected._days);

    /// <inheritdoc />
    public override int GetHashCode()
    {
        int mask = 0;
        foreach (DayOfWeek day in _days)
        {
            mask |= 1 << (int)day;
        }

        return mask;
    }

    private static int OrderFromMonday(DayOfWeek day) => ((int)day + 6) % 7;

    private static string ShortName(DayOfWeek day) => day switch
    {
        DayOfWeek.Monday => "Пн",
        DayOfWeek.Tuesday => "Вт",
        DayOfWeek.Wednesday => "Ср",
        DayOfWeek.Thursday => "Чт",
        DayOfWeek.Friday => "Пт",
        DayOfWeek.Saturday => "Сб",
        DayOfWeek.Sunday => "Нд",
        _ => throw new ArgumentOutOfRangeException(nameof(day), day, "Недопустимий день тижня.")
    };
}

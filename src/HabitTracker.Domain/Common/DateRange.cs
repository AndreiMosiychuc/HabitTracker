using HabitTracker.Domain.Exceptions;

namespace HabitTracker.Domain.Common;

/// <summary>
/// Діапазон календарних дат, обидва кінці включно. Незмінний об'єкт-значення.
/// Використовується розкладами, статистикою та календарем замість пар окремих дат.
/// </summary>
public readonly record struct DateRange
{
    /// <summary>Створює діапазон дат.</summary>
    /// <param name="start">Перший день діапазону.</param>
    /// <param name="end">Останній день діапазону.</param>
    /// <exception cref="ValidationException">Початок пізніший за кінець.</exception>
    public DateRange(DateOnly start, DateOnly end)
    {
        if (start > end)
        {
            throw new ValidationException(
                nameof(Start), "Початок діапазону не може бути пізнішим за його кінець.");
        }

        Start = start;
        End = end;
    }

    /// <summary>Перший день діапазону.</summary>
    public DateOnly Start { get; }

    /// <summary>Останній день діапазону.</summary>
    public DateOnly End { get; }

    /// <summary>Кількість днів у діапазоні (кінці включно).</summary>
    public int DayCount => End.DayNumber - Start.DayNumber + 1;

    /// <summary>Усі дні діапазону від початку до кінця.</summary>
    public IEnumerable<DateOnly> Days
    {
        get
        {
            for (DateOnly day = Start; day <= End; day = day.AddDays(1))
            {
                yield return day;
            }
        }
    }

    /// <summary>Перевіряє, чи входить дата до діапазону.</summary>
    public bool Contains(DateOnly date) => date >= Start && date <= End;

    /// <summary>Повертає спільну частину двох діапазонів або <c>null</c>, якщо вони не перетинаються.</summary>
    public DateRange? Intersect(DateRange other)
    {
        DateOnly start = Start > other.Start ? Start : other.Start;
        DateOnly end = End < other.End ? End : other.End;
        return start <= end ? new DateRange(start, end) : null;
    }

    /// <summary>Тиждень (понеділок–неділя), якому належить указана дата.</summary>
    public static DateRange ForWeek(DateOnly anyDay)
    {
        int offsetFromMonday = ((int)anyDay.DayOfWeek + 6) % 7;
        DateOnly monday = anyDay.AddDays(-offsetFromMonday);
        return new DateRange(monday, monday.AddDays(6));
    }

    /// <summary>Календарний місяць (від 1-го числа до останнього дня), якому належить указана дата.</summary>
    public static DateRange ForMonth(DateOnly anyDay)
    {
        DateOnly first = new(anyDay.Year, anyDay.Month, 1);
        DateOnly last = first.AddMonths(1).AddDays(-1);
        return new DateRange(first, last);
    }
}

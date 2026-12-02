using HabitTracker.Application.Models;
using HabitTracker.Application.Services;
using HabitTracker.Domain.Common;

namespace HabitTracker.Presentation.ViewModels;

/// <summary>Клітинка календаря: підсумок одного дня.</summary>
public sealed record CalendarDay(DateOnly Date, int Completed, int Planned, int Missed)
{
    /// <summary>Частка виконаного від запланованого (0..1); null — на цей день нічого не заплановано.</summary>
    public double? Ratio => Planned == 0 ? null : (double)Completed / Planned;
}

/// <summary>Дані екрана «Календар»: місяць, підсумки днів і деталі вибраного дня.</summary>
public sealed class CalendarViewModel
{
    private readonly IStatisticsService _statistics;
    private readonly TimeProvider _time;

    /// <summary>Створює CalendarViewModel із потрібними залежностями.</summary>
    public CalendarViewModel(IStatisticsService statistics, TimeProvider time)
    {
        _statistics = statistics ?? throw new ArgumentNullException(nameof(statistics));
        _time = time ?? throw new ArgumentNullException(nameof(time));
        DateOnly today = Formatting.Today(time);
        Month = new DateOnly(today.Year, today.Month, 1);
        SelectedDate = today;
    }

    /// <summary>Перший день показаного місяця.</summary>
    public DateOnly Month { get; private set; }

    /// <summary>Вибраний день.</summary>
    public DateOnly SelectedDate { get; set; }

    /// <summary>Підсумки днів показаного місяця.</summary>
    public IReadOnlyList<CalendarDay> Days { get; private set; } = Array.Empty<CalendarDay>();

    /// <summary>Підсумок вибраного дня зі списком звичок.</summary>
    public DaySummary? Details { get; private set; }

    /// <summary>Заголовок місяця.</summary>
    public string Title => Formatting.MonthTitle(Month);

    /// <summary>Попередній місяць.</summary>
    public void GoPreviousMonth() => Month = Month.AddMonths(-1);

    /// <summary>Наступний місяць.</summary>
    public void GoNextMonth() => Month = Month.AddMonths(1);

    /// <summary>Повертається до поточного місяця й вибирає сьогодні.</summary>
    public void GoToday()
    {
        DateOnly today = Formatting.Today(_time);
        Month = new DateOnly(today.Year, today.Month, 1);
        SelectedDate = today;
    }

    /// <summary>Перераховує підсумки днів місяця та деталі вибраного дня.</summary>
    public void Refresh()
    {
        DateRange range = DateRange.ForMonth(Month);
        Days = range.Days
            .Select(date =>
            {
                DaySummary summary = _statistics.GetDaySummary(date);
                return new CalendarDay(date, summary.Completed, summary.Planned, summary.Missed);
            })
            .ToList();

        Details = _statistics.GetDaySummary(SelectedDate);
    }
}

using System.Globalization;
using HabitTracker.Domain.Enums;

namespace HabitTracker.Presentation.ViewModels;

/// <summary>Спільні дрібні функції ViewModel: поточна дата й текстові подання значень. Без залежності від WinForms.</summary>
public static class Formatting
{
    private static readonly CultureInfo Ukrainian = new("uk-UA");

    /// <summary>Поточна локальна дата за вказаним джерелом часу.</summary>
    public static DateOnly Today(TimeProvider time)
    {
        ArgumentNullException.ThrowIfNull(time);
        return DateOnly.FromDateTime(time.GetLocalNow().DateTime);
    }

    /// <summary>Відсоток для показу; відсутні дані (null) показуються тире, а не нулем.</summary>
    public static string Percent(double? value) =>
        value is { } rate ? $"{Math.Round(rate, MidpointRounding.AwayFromZero):0}%" : "—";

    /// <summary>Дата у форматі «пн, 09.11.2026».</summary>
    public static string LongDate(DateOnly date) =>
        date.ToString("ddd, dd.MM.yyyy", Ukrainian);

    /// <summary>Місяць і рік: «листопад 2026».</summary>
    public static string MonthTitle(DateOnly date) =>
        date.ToString("MMMM yyyy", Ukrainian);

    /// <summary>Коротка назва дня тижня.</summary>
    public static string ShortDayName(DayOfWeek day) =>
        Ukrainian.DateTimeFormat.GetAbbreviatedDayName(day);

    /// <summary>Підпис статусу дня для користувача.</summary>
    public static string StatusText(DayStatus status) => status switch
    {
        DayStatus.Completed => "Виконано",
        DayStatus.Pending => "Очікує",
        DayStatus.Missed => "Пропущено",
        DayStatus.Upcoming => "Попереду",
        _ => "Не заплановано"
    };

    /// <summary>Підпис серії: «5 дн.» або тире.</summary>
    public static string Streak(int days) => days > 0 ? $"{days} дн." : "—";
}

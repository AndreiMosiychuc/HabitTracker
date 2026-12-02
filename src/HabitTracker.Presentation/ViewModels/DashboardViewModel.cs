using HabitTracker.Application.Models;
using HabitTracker.Application.Services;
using HabitTracker.Domain.Entities;
using HabitTracker.Domain.Enums;

namespace HabitTracker.Presentation.ViewModels;

/// <summary>Рядок списку звичок на вибраний день.</summary>
public sealed record DayRow(Guid HabitId, string Name, string CategoryName, DayStatus Status, string StreakText);

/// <summary>Дані головної панелі: підсумки та список звичок дня з можливістю відмітки.</summary>
public sealed class DashboardViewModel
{
    private readonly IStatisticsService _statistics;
    private readonly ICompletionService _completion;
    private readonly ICategoryService _categories;
    private readonly TimeProvider _time;

    /// <summary>Створює DashboardViewModel із потрібними залежностями.</summary>
    public DashboardViewModel(
        IStatisticsService statistics,
        ICompletionService completion,
        ICategoryService categories,
        TimeProvider time)
    {
        _statistics = statistics ?? throw new ArgumentNullException(nameof(statistics));
        _completion = completion ?? throw new ArgumentNullException(nameof(completion));
        _categories = categories ?? throw new ArgumentNullException(nameof(categories));
        _time = time ?? throw new ArgumentNullException(nameof(time));
        Date = Formatting.Today(time);
    }

    /// <summary>Вибраний день.</summary>
    public DateOnly Date { get; private set; }

    /// <summary>Поточна дата.</summary>
    public DateOnly Today => Formatting.Today(_time);

    /// <summary>Чи вибрано сьогодні.</summary>
    public bool IsToday => Date == Today;

    /// <summary>Підсумок вибраного дня.</summary>
    public DaySummary Summary { get; private set; } = new(default, 0, 0, 0, Array.Empty<HabitDayStatus>());

    /// <summary>Загальні показники (активні звички, тиждень, місяць, найкраща серія).</summary>
    public DashboardSummary? Overview { get; private set; }

    /// <summary>Звички вибраного дня.</summary>
    public IReadOnlyList<DayRow> Rows { get; private set; } = Array.Empty<DayRow>();

    /// <summary>Переходить на день назад.</summary>
    public void GoPrevious() => Date = Date.AddDays(-1);

    /// <summary>Переходить на день уперед, але не далі за сьогодні.</summary>
    public void GoNext()
    {
        if (Date < Today)
        {
            Date = Date.AddDays(1);
        }
    }

    /// <summary>Повертається на сьогодні.</summary>
    public void GoToday() => Date = Today;

    /// <summary>Перечитує дані з сервісів.</summary>
    public void Refresh()
    {
        Overview = _statistics.GetDashboard();
        Summary = _statistics.GetDaySummary(Date);

        Dictionary<Guid, string> names = _categories.GetAll().ToDictionary(category => category.Id, category => category.Name);
        Rows = Summary.Items
            .Select(item => new DayRow(
                item.Habit.Id,
                item.Habit.Name,
                names.GetValueOrDefault(item.Habit.CategoryId, "—"),
                item.Status,
                Formatting.Streak(_statistics.GetStreak(item.Habit.Id).Current)))
            .OrderBy(row => row.Name, StringComparer.CurrentCultureIgnoreCase)
            .ToList();
    }

    /// <summary>Чи можна змінювати відмітку за рядком (майбутні дні відмічати не можна).</summary>
    public bool CanToggle(DayRow row)
    {
        ArgumentNullException.ThrowIfNull(row);
        return row.Status is DayStatus.Completed or DayStatus.Pending or DayStatus.Missed;
    }

    /// <summary>Перемикає відмітку виконання: виконану — скасовує, інакше — ставить.</summary>
    public async Task ToggleAsync(Guid habitId)
    {
        if (_completion.IsCompleted(habitId, Date))
        {
            await _completion.UnmarkAsync(habitId, Date);
        }
        else
        {
            await _completion.MarkCompletedAsync(habitId, Date);
        }

        Refresh();
    }
}

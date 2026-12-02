using HabitTracker.Application.Models;
using HabitTracker.Domain.Common;
using HabitTracker.Domain.Entities;
using HabitTracker.Domain.Enums;
using HabitTracker.Domain.Exceptions;
using HabitTracker.Domain.Repositories;

namespace HabitTracker.Application.Services;

/// <summary>Агрегована статистика. Лише читає дані й нічого не змінює.</summary>
public sealed class StatisticsService : IStatisticsService
{
    private readonly IHabitRepository _habits;
    private readonly IHabitRecordRepository _records;
    private readonly IStreakCalculator _streaks;
    private readonly TimeProvider _time;

    /// <summary>Створює сервіс.</summary>
    public StatisticsService(
        IHabitRepository habits,
        IHabitRecordRepository records,
        IStreakCalculator streaks,
        TimeProvider time)
    {
        _habits = habits;
        _records = records;
        _streaks = streaks;
        _time = time;
    }

    /// <inheritdoc />
    public DaySummary GetDaySummary(DateOnly date)
    {
        IReadOnlyList<HabitDayStatus> items =
            HabitMetrics.GetDayStatuses(ActiveHabits(), _records, date, _time.GetToday());

        return new DaySummary(
            date,
            items.Count(item => item.Status == DayStatus.Completed),
            items.Count(item => item.Status == DayStatus.Pending),
            items.Count(item => item.Status == DayStatus.Missed),
            items);
    }

    /// <inheritdoc />
    public PeriodStatistics GetPeriodStatistics(DateRange range)
    {
        DateOnly today = _time.GetToday();
        Dictionary<Guid, HashSet<DateOnly>> doneByHabit = GroupRecords();
        int completed = 0;
        int missed = 0;
        int pending = 0;

        foreach (Habit habit in ActiveHabits())
        {
            IReadOnlySet<DateOnly> done = doneByHabit.GetValueOrDefault(habit.Id) ?? new HashSet<DateOnly>();
            (int c, int m, int p) = HabitMetrics.CountStatuses(habit, range, done, today);
            completed += c;
            missed += m;
            pending += p;
        }

        return new PeriodStatistics(range, completed, missed, pending, HabitMetrics.Rate(completed, missed));
    }

    /// <inheritdoc />
    public PeriodStatistics GetHabitStatistics(Guid habitId, DateRange range)
    {
        Habit habit = _habits.GetById(habitId) ?? throw new NotFoundException("Звичку", habitId);
        (int c, int m, int p) = HabitMetrics.CountStatuses(
            habit, range, HabitMetrics.CompletedDates(_records, habitId), _time.GetToday());
        return new PeriodStatistics(range, c, m, p, HabitMetrics.Rate(c, m));
    }

    /// <inheritdoc />
    public HabitStreak GetStreak(Guid habitId)
    {
        Habit habit = _habits.GetById(habitId) ?? throw new NotFoundException("Звичку", habitId);
        return _streaks.Calculate(habit, HabitMetrics.CompletedDates(_records, habitId), _time.GetToday());
    }

    /// <inheritdoc />
    public PeriodComparison Compare(DateRange current, DateRange previous) =>
        new(GetPeriodStatistics(current), GetPeriodStatistics(previous));

    /// <inheritdoc />
    public DashboardSummary GetDashboard()
    {
        DateOnly today = _time.GetToday();
        List<Habit> active = ActiveHabits().ToList();

        return new DashboardSummary(
            active.Count,
            GetDaySummary(today),
            GetPeriodStatistics(DateRange.ForWeek(today)),
            GetPeriodStatistics(DateRange.ForMonth(today)),
            FindBestStreak(active, today));
    }

    private BestStreakInfo? FindBestStreak(List<Habit> active, DateOnly today)
    {
        BestStreakInfo? best = null;
        DateTime bestCreated = DateTime.MaxValue;

        foreach (Habit habit in active)
        {
            int length = _streaks.Calculate(habit, HabitMetrics.CompletedDates(_records, habit.Id), today).Longest;
            bool isBetter = length > (best?.Length ?? 0)
                || (best is not null && length == best.Length && habit.CreatedAtUtc < bestCreated);

            if (isBetter && length > 0)
            {
                best = new BestStreakInfo(habit.Id, habit.Name, length);
                bestCreated = habit.CreatedAtUtc;
            }
        }

        return best;
    }

    private IEnumerable<Habit> ActiveHabits() =>
        _habits.GetAll().Where(habit => habit.Status == HabitStatus.Active);

    private Dictionary<Guid, HashSet<DateOnly>> GroupRecords()
    {
        var result = new Dictionary<Guid, HashSet<DateOnly>>();
        foreach (HabitRecord record in _records.GetAll())
        {
            if (!result.TryGetValue(record.HabitId, out HashSet<DateOnly>? dates))
            {
                dates = new HashSet<DateOnly>();
                result[record.HabitId] = dates;
            }

            dates.Add(record.Date);
        }

        return result;
    }
}

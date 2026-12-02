using HabitTracker.Application.Models;
using HabitTracker.Application.Services;
using HabitTracker.Domain.Common;
using HabitTracker.Domain.Entities;
using HabitTracker.Domain.Enums;

namespace HabitTracker.Presentation.ViewModels;

/// <summary>Тип періоду аналізу.</summary>
public enum StatisticsPeriod
{
    /// <summary>Тиждень (понеділок–неділя).</summary>
    Week,

    /// <summary>Календарний місяць.</summary>
    Month
}

/// <summary>Рядок таблиці статистики окремої звички.</summary>
public sealed record HabitStatRow(string Name, int Completed, int Missed, double? Rate, int CurrentStreak, int LongestStreak);

/// <summary>Дані екрана «Статистика»: вибраний період, порівняння з попереднім і розбивка за звичками.</summary>
public sealed class StatisticsViewModel
{
    private readonly IStatisticsService _statistics;
    private readonly IHabitService _habits;
    private readonly TimeProvider _time;

    /// <summary>Створює StatisticsViewModel із потрібними залежностями.</summary>
    public StatisticsViewModel(IStatisticsService statistics, IHabitService habits, TimeProvider time)
    {
        _statistics = statistics ?? throw new ArgumentNullException(nameof(statistics));
        _habits = habits ?? throw new ArgumentNullException(nameof(habits));
        _time = time ?? throw new ArgumentNullException(nameof(time));
    }

    /// <summary>Вибраний тип періоду.</summary>
    public StatisticsPeriod Period { get; set; } = StatisticsPeriod.Week;

    /// <summary>Діапазон поточного періоду.</summary>
    public DateRange CurrentRange { get; private set; }

    /// <summary>Діапазон попереднього періоду.</summary>
    public DateRange PreviousRange { get; private set; }

    /// <summary>Порівняння поточного періоду з попереднім.</summary>
    public PeriodComparison? Comparison { get; private set; }

    /// <summary>Загальні показники.</summary>
    public DashboardSummary? Overview { get; private set; }

    /// <summary>Статистика за звичками.</summary>
    public IReadOnlyList<HabitStatRow> Rows { get; private set; } = Array.Empty<HabitStatRow>();

    /// <summary>Підпис періоду для заголовка.</summary>
    public string RangeTitle =>
        $"{CurrentRange.Start:dd.MM.yyyy} – {CurrentRange.End:dd.MM.yyyy}";

    /// <summary>Підпис зміни відсотка виконання порівняно з попереднім періодом.</summary>
    public string DeltaText
    {
        get
        {
            if (Comparison?.RateDelta is not { } delta)
            {
                return "Немає даних для порівняння";
            }

            string sign = delta > 0 ? "+" : string.Empty;
            return $"{sign}{Math.Round(delta, MidpointRounding.AwayFromZero):0} в.п. до попереднього періоду";
        }
    }

    /// <summary>Перераховує показники для вибраного періоду.</summary>
    public void Refresh()
    {
        DateOnly today = Formatting.Today(_time);
        if (Period == StatisticsPeriod.Week)
        {
            CurrentRange = DateRange.ForWeek(today);
            PreviousRange = DateRange.ForWeek(CurrentRange.Start.AddDays(-1));
        }
        else
        {
            CurrentRange = DateRange.ForMonth(today);
            PreviousRange = DateRange.ForMonth(CurrentRange.Start.AddDays(-1));
        }

        Overview = _statistics.GetDashboard();
        Comparison = _statistics.Compare(CurrentRange, PreviousRange);

        Rows = _habits.GetAll()
            .Where(habit => habit.Status == HabitStatus.Active)
            .OrderBy(habit => habit.Name, StringComparer.CurrentCultureIgnoreCase)
            .Select(habit => BuildRow(habit))
            .ToList();
    }

    private HabitStatRow BuildRow(Habit habit)
    {
        PeriodStatistics stats = _statistics.GetHabitStatistics(habit.Id, CurrentRange);
        HabitStreak streak = _statistics.GetStreak(habit.Id);
        return new HabitStatRow(habit.Name, stats.Completed, stats.Missed, stats.CompletionRate, streak.Current, streak.Longest);
    }
}

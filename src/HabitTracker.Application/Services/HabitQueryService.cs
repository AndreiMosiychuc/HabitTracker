using HabitTracker.Application.Models;
using HabitTracker.Domain.Common;
using HabitTracker.Domain.Entities;
using HabitTracker.Domain.Enums;
using HabitTracker.Domain.Exceptions;
using HabitTracker.Domain.Repositories;

namespace HabitTracker.Application.Services;

/// <summary>
/// Пошук, фільтрація й сортування. Способи сортування зберігаються як делегати у словнику:
/// новий критерій додається записом у словник, а не новою гілкою <c>switch</c> (принцип OCP).
/// </summary>
public sealed class HabitQueryService : IHabitQueryService
{
    private static readonly IReadOnlyDictionary<HabitSortField, Func<HabitOverview, IComparable?>> SortKeys =
        new Dictionary<HabitSortField, Func<HabitOverview, IComparable?>>
        {
            [HabitSortField.Name] = overview => overview.Habit.Name,
            [HabitSortField.CreatedAt] = overview => overview.Habit.CreatedAtUtc,
            [HabitSortField.CurrentStreak] = overview => overview.Streak.Current,
            [HabitSortField.BestStreak] = overview => overview.Streak.Longest,
            [HabitSortField.CompletionRate] = overview => overview.CompletionRate
        };

    private readonly IHabitRepository _habits;
    private readonly ICategoryRepository _categories;
    private readonly IHabitRecordRepository _records;
    private readonly IStreakCalculator _streaks;
    private readonly TimeProvider _time;

    /// <summary>Створює сервіс.</summary>
    public HabitQueryService(
        IHabitRepository habits,
        ICategoryRepository categories,
        IHabitRecordRepository records,
        IStreakCalculator streaks,
        TimeProvider time)
    {
        _habits = habits;
        _categories = categories;
        _records = records;
        _streaks = streaks;
        _time = time;
    }

    /// <inheritdoc />
    public IReadOnlyList<HabitOverview> Search(HabitQuery query)
    {
        ArgumentNullException.ThrowIfNull(query);

        if (!SortKeys.TryGetValue(query.SortBy, out Func<HabitOverview, IComparable?>? key))
        {
            throw new ValidationException(nameof(query.SortBy), "Невідоме поле сортування.");
        }

        DateOnly today = _time.GetToday();
        IEnumerable<Habit> habits = _habits.GetAll();

        if (query.Status is { } status)
        {
            habits = habits.Where(habit => habit.Status == status);
        }

        if (query.CategoryId is { } categoryId)
        {
            habits = habits.Where(habit => habit.CategoryId == categoryId);
        }

        string? text = query.SearchText?.Trim();
        if (!string.IsNullOrEmpty(text))
        {
            habits = habits.Where(habit => habit.Name.Contains(text, StringComparison.OrdinalIgnoreCase));
        }

        IEnumerable<HabitOverview> overviews = habits.Select(habit => BuildOverview(habit, today));
        var comparer = new KeyComparer();

        IOrderedEnumerable<HabitOverview> ordered = query.Descending
            ? overviews.OrderByDescending(key, comparer)
            : overviews.OrderBy(key, comparer);

        // Додатковий ключ робить порядок стабільним за однакових значень.
        return ordered.ThenBy(overview => (IComparable?)overview.Habit.Name, comparer).ToList();
    }

    private HabitOverview BuildOverview(Habit habit, DateOnly today)
    {
        HashSet<DateOnly> done = HabitMetrics.CompletedDates(_records, habit.Id);
        HabitStreak streak = _streaks.Calculate(habit, done, today);

        double? rate = null;
        if (habit.StartDate <= today)
        {
            (int completed, int missed, _) = HabitMetrics.CountStatuses(
                habit, new DateRange(habit.StartDate, today), done, today);
            rate = HabitMetrics.Rate(completed, missed);
        }

        string? categoryName = _categories.GetById(habit.CategoryId)?.Name;
        DayStatus todayStatus = habit.GetStatusOn(today, done.Contains(today), today);
        return new HabitOverview(habit, categoryName, streak, rate, todayStatus);
    }

    /// <summary>Порівнювач ключів: <c>null</c> найменший, рядки — без урахування регістру.</summary>
    private sealed class KeyComparer : IComparer<IComparable?>
    {
        public int Compare(IComparable? x, IComparable? y)
        {
            if (x is null)
            {
                return y is null ? 0 : -1;
            }

            if (y is null)
            {
                return 1;
            }

            if (x is string left && y is string right)
            {
                return StringComparer.InvariantCultureIgnoreCase.Compare(left, right);
            }

            return x.CompareTo(y);
        }
    }
}

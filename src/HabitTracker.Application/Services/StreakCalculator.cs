using HabitTracker.Application.Models;
using HabitTracker.Domain.Entities;

namespace HabitTracker.Application.Services;

/// <summary>
/// Обчислює серії одним проходом від дати початку до останнього «закритого» дня.
/// Незаплановані дні пропускаються й серію не рвуть; пропущений запланований день обнуляє лічильник;
/// сьогоднішній запланований день без відмітки ще не рахується (він «очікує»).
/// Складність O(D), де D — кількість днів від початку до сьогодні.
/// </summary>
public sealed class StreakCalculator : IStreakCalculator
{
    /// <inheritdoc />
    public HabitStreak Calculate(Habit habit, IReadOnlySet<DateOnly> completedDates, DateOnly today)
    {
        ArgumentNullException.ThrowIfNull(habit);
        ArgumentNullException.ThrowIfNull(completedDates);

        DateOnly last = today;
        if (habit.IsScheduledOn(today) && !completedDates.Contains(today))
        {
            last = today.AddDays(-1);
        }

        int run = 0;
        int longest = 0;
        DateOnly? runStart = null;
        DateOnly? longestStart = null;
        DateOnly? longestEnd = null;

        for (DateOnly day = habit.StartDate; day <= last; day = day.AddDays(1))
        {
            if (!habit.IsScheduledOn(day))
            {
                continue;
            }

            if (completedDates.Contains(day))
            {
                if (run == 0)
                {
                    runStart = day;
                }

                run++;
                if (run > longest)
                {
                    longest = run;
                    longestStart = runStart;
                    longestEnd = day;
                }
            }
            else
            {
                run = 0;
                runStart = null;
            }
        }

        return new HabitStreak(run, longest, longestStart, longestEnd);
    }
}

using HabitTracker.Application.Models;
using HabitTracker.Domain.Common;
using HabitTracker.Domain.Entities;
using HabitTracker.Domain.Enums;
using HabitTracker.Domain.Repositories;

namespace HabitTracker.Application.Services;

/// <summary>
/// Спільні розрахунки статусів і відсотків. Існує, щоб облік виконання, статистика й пошук
/// не дублювали однакову логіку (принцип DRY); сам статус дня визначає <see cref="Habit.GetStatusOn"/>.
/// </summary>
internal static class HabitMetrics
{
    /// <summary>Множина дат, за які звичку відмічено виконаною.</summary>
    public static HashSet<DateOnly> CompletedDates(IHabitRecordRepository records, Guid habitId) =>
        records.GetByHabit(habitId).Select(record => record.Date).ToHashSet();

    /// <summary>Статуси заплановані на дату звичок (звички без запланованого дня пропускаються).</summary>
    public static IReadOnlyList<HabitDayStatus> GetDayStatuses(
        IEnumerable<Habit> habits, IHabitRecordRepository records, DateOnly date, DateOnly today)
    {
        var result = new List<HabitDayStatus>();
        foreach (Habit habit in habits)
        {
            DayStatus status = habit.GetStatusOn(date, records.Exists(habit.Id, date), today);
            if (status != DayStatus.NotScheduled)
            {
                result.Add(new HabitDayStatus(habit, status));
            }
        }

        return result;
    }

    /// <summary>
    /// Рахує виконані, пропущені й очікувані дні звички в періоді. Період обмежується
    /// датою початку звички та сьогоднішнім днем: майбутнє не враховується.
    /// </summary>
    public static (int Completed, int Missed, int Pending) CountStatuses(
        Habit habit, DateRange range, IReadOnlySet<DateOnly> completedDates, DateOnly today)
    {
        DateOnly start = range.Start > habit.StartDate ? range.Start : habit.StartDate;
        DateOnly end = range.End < today ? range.End : today;
        int completed = 0;
        int missed = 0;
        int pending = 0;

        for (DateOnly day = start; day <= end; day = day.AddDays(1))
        {
            switch (habit.GetStatusOn(day, completedDates.Contains(day), today))
            {
                case DayStatus.Completed:
                    completed++;
                    break;
                case DayStatus.Missed:
                    missed++;
                    break;
                case DayStatus.Pending:
                    pending++;
                    break;
            }
        }

        return (completed, missed, pending);
    }

    /// <summary>Відсоток виконання; <c>null</c>, якщо знаменник дорівнює нулю.</summary>
    public static double? Rate(int completed, int missed)
    {
        int total = completed + missed;
        return total == 0 ? null : completed * 100.0 / total;
    }
}

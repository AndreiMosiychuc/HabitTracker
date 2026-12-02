using HabitTracker.Domain.Exceptions;
using HabitTracker.Domain.Scheduling;
using HabitTracker.Infrastructure.Dto;

namespace HabitTracker.Infrastructure.Mapping;

/// <summary>
/// Перетворення розкладів між сутностями та DTO. Це єдине місце в Infrastructure,
/// яке знає про всі типи розкладів: новий тип потребує тут одного нового рядка (OCP).
/// </summary>
internal static class ScheduleMapper
{
    private const string DailyType = "Daily";
    private const string SelectedDaysType = "SelectedDays";

    public static ScheduleDto ToDto(HabitSchedule schedule) => schedule switch
    {
        DailySchedule => new ScheduleDto { Type = DailyType },
        SelectedDaysSchedule selected => new ScheduleDto
        {
            Type = SelectedDaysType,
            Days = selected.Days.OrderBy(day => ((int)day + 6) % 7).Select(day => (int)day).ToList()
        },
        _ => throw new StorageException($"Розклад типу {schedule.GetType().Name} не підтримується сховищем.")
    };

    public static HabitSchedule ToEntity(ScheduleDto? dto)
    {
        if (dto is null)
        {
            throw new StorageException("У файлі відсутній розклад звички.");
        }

        return dto.Type switch
        {
            DailyType => new DailySchedule(),
            SelectedDaysType => new SelectedDaysSchedule((dto.Days ?? new List<int>()).Select(day => (DayOfWeek)day)),
            _ => throw new StorageException($"У файлі вказано невідомий тип розкладу: «{dto.Type}».")
        };
    }
}

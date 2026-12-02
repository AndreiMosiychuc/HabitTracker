using HabitTracker.Domain.Entities;
using HabitTracker.Domain.Enums;
using HabitTracker.Domain.Exceptions;
using HabitTracker.Infrastructure.Dto;

namespace HabitTracker.Infrastructure.Mapping;

/// <summary>Допоміжні перетворення для мапперів.</summary>
internal static class MappingHelpers
{
    /// <summary>
    /// Приводить час із файлу до UTC: значення без ознаки пояса вважається UTC,
    /// локальне перераховується. Це робить читання файлу, відредагованого вручну, поблажливішим.
    /// </summary>
    public static DateTime EnsureUtc(DateTime value) => value.Kind switch
    {
        DateTimeKind.Utc => value,
        DateTimeKind.Local => value.ToUniversalTime(),
        _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
    };
}

/// <summary>Перетворення звичок між сутністю та DTO.</summary>
internal static class HabitMapper
{
    public static HabitDto ToDto(Habit habit) => new()
    {
        Id = habit.Id,
        Name = habit.Name,
        Description = habit.Description,
        CategoryId = habit.CategoryId,
        Schedule = ScheduleMapper.ToDto(habit.Schedule),
        StartDate = habit.StartDate,
        Status = habit.Status.ToString(),
        CreatedAtUtc = habit.CreatedAtUtc
    };

    public static Habit ToEntity(HabitDto dto)
    {
        if (!Enum.TryParse(dto.Status, ignoreCase: true, out HabitStatus status) || !Enum.IsDefined(status))
        {
            throw new StorageException($"У файлі вказано невідомий статус звички: «{dto.Status}».");
        }

        return new Habit(
            dto.Id,
            dto.Name,
            dto.CategoryId,
            ScheduleMapper.ToEntity(dto.Schedule),
            dto.StartDate,
            dto.Description,
            status,
            MappingHelpers.EnsureUtc(dto.CreatedAtUtc));
    }
}

/// <summary>Перетворення категорій між сутністю та DTO.</summary>
internal static class CategoryMapper
{
    public static CategoryDto ToDto(Category category) => new()
    {
        Id = category.Id,
        Name = category.Name,
        ColorHex = category.ColorHex
    };

    public static Category ToEntity(CategoryDto dto) => new(dto.Id, dto.Name, dto.ColorHex);
}

/// <summary>Перетворення записів виконання між сутністю та DTO.</summary>
internal static class HabitRecordMapper
{
    public static HabitRecordDto ToDto(HabitRecord record) => new()
    {
        Id = record.Id,
        HabitId = record.HabitId,
        Date = record.Date,
        CompletedAtUtc = record.CompletedAtUtc
    };

    public static HabitRecord ToEntity(HabitRecordDto dto) =>
        new(dto.Id, dto.HabitId, dto.Date, MappingHelpers.EnsureUtc(dto.CompletedAtUtc));
}

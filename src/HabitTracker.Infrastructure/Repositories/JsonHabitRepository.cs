using HabitTracker.Application.Abstractions;
using HabitTracker.Domain.Entities;
using HabitTracker.Domain.Repositories;
using HabitTracker.Infrastructure.Dto;
using HabitTracker.Infrastructure.Mapping;
using HabitTracker.Infrastructure.Storage;

namespace HabitTracker.Infrastructure.Repositories;

/// <summary>JSON-сховище звичок (<c>habits.json</c>).</summary>
public sealed class JsonHabitRepository : JsonRepositoryBase<Habit, HabitDto>, IHabitRepository
{
    /// <summary>Створює репозиторій звичок.</summary>
    public JsonHabitRepository(
        JsonFileStore store,
        string filePath,
        IAppLogger? logger = null,
        bool quarantineCorruptFiles = true)
        : base(store, filePath, logger, quarantineCorruptFiles)
    {
    }

    /// <inheritdoc />
    protected override string EntityDisplayName => "Звичка";

    /// <inheritdoc />
    protected override HabitDto ToDto(Habit entity) => HabitMapper.ToDto(entity);

    /// <inheritdoc />
    protected override Habit ToEntity(HabitDto dto) => HabitMapper.ToEntity(dto);
}

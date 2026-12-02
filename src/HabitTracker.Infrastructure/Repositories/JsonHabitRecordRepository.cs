using HabitTracker.Application.Abstractions;
using HabitTracker.Domain.Entities;
using HabitTracker.Domain.Exceptions;
using HabitTracker.Domain.Repositories;
using HabitTracker.Infrastructure.Dto;
using HabitTracker.Infrastructure.Mapping;
using HabitTracker.Infrastructure.Storage;

namespace HabitTracker.Infrastructure.Repositories;

/// <summary>
/// JSON-сховище записів виконання (<c>records.json</c>). Тримає індекси в пам'яті:
/// пара (звичка, дата) перевіряється за O(1), записи звички — за ідентифікатором звички.
/// Дубль пари — друга лінія захисту після перевірки в сервісі.
/// </summary>
public sealed class JsonHabitRecordRepository : JsonRepositoryBase<HabitRecord, HabitRecordDto>, IHabitRecordRepository
{
    private readonly Dictionary<(Guid HabitId, DateOnly Date), HabitRecord> _byKey = new();
    private readonly Dictionary<Guid, List<HabitRecord>> _byHabit = new();

    /// <summary>Створює репозиторій записів виконання.</summary>
    public JsonHabitRecordRepository(
        JsonFileStore store,
        string filePath,
        IAppLogger? logger = null,
        bool quarantineCorruptFiles = true)
        : base(store, filePath, logger, quarantineCorruptFiles)
    {
    }

    /// <inheritdoc />
    protected override string EntityDisplayName => "Запис виконання";

    /// <inheritdoc />
    public bool Exists(Guid habitId, DateOnly date) => _byKey.ContainsKey((habitId, date));

    /// <inheritdoc />
    public IReadOnlyList<HabitRecord> GetByHabit(Guid habitId) =>
        _byHabit.TryGetValue(habitId, out List<HabitRecord>? records) ? records.ToArray() : Array.Empty<HabitRecord>();

    /// <inheritdoc />
    public IReadOnlyList<HabitRecord> GetByDate(DateOnly date) =>
        CurrentItems.Where(record => record.Date == date).ToArray();

    /// <inheritdoc />
    public Task<int> RemoveByHabitAsync(Guid habitId) => RemoveWhereAsync(record => record.HabitId == habitId);

    /// <inheritdoc />
    public async Task<bool> RemoveAsync(Guid habitId, DateOnly date) =>
        await RemoveWhereAsync(record => record.HabitId == habitId && record.Date == date) > 0;

    /// <inheritdoc />
    protected override void ValidateUnique(HabitRecord item)
    {
        if (_byKey.ContainsKey((item.HabitId, item.Date)))
        {
            throw new DuplicateRecordException(item.HabitId, item.Date);
        }
    }

    /// <inheritdoc />
    protected override void OnAdded(HabitRecord item)
    {
        _byKey[(item.HabitId, item.Date)] = item;
        if (!_byHabit.TryGetValue(item.HabitId, out List<HabitRecord>? records))
        {
            records = new List<HabitRecord>();
            _byHabit[item.HabitId] = records;
        }

        records.Add(item);
    }

    /// <inheritdoc />
    protected override void OnRemoved(HabitRecord item)
    {
        _byKey.Remove((item.HabitId, item.Date));
        if (_byHabit.TryGetValue(item.HabitId, out List<HabitRecord>? records))
        {
            records.Remove(item);
            if (records.Count == 0)
            {
                _byHabit.Remove(item.HabitId);
            }
        }
    }

    /// <inheritdoc />
    protected override void OnCleared()
    {
        _byKey.Clear();
        _byHabit.Clear();
    }

    /// <inheritdoc />
    protected override HabitRecordDto ToDto(HabitRecord entity) => HabitRecordMapper.ToDto(entity);

    /// <inheritdoc />
    protected override HabitRecord ToEntity(HabitRecordDto dto) => HabitRecordMapper.ToEntity(dto);
}

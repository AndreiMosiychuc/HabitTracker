using HabitTracker.Application.Events;
using HabitTracker.Application.Models;
using HabitTracker.Domain.Entities;
using HabitTracker.Domain.Exceptions;
using HabitTracker.Domain.Repositories;

namespace HabitTracker.Application.Services;

/// <summary>
/// Облік виконання. Правила щодо дати перевіряє сама звичка (<see cref="Habit.CreateRecord"/>),
/// унікальність пари (звичка, дата) — цей сервіс, а другою лінією захисту — репозиторій.
/// </summary>
public sealed class CompletionService : ICompletionService
{
    private readonly IHabitRepository _habits;
    private readonly IHabitRecordRepository _records;
    private readonly TimeProvider _time;

    /// <summary>Створює сервіс.</summary>
    public CompletionService(IHabitRepository habits, IHabitRecordRepository records, TimeProvider time)
    {
        _habits = habits;
        _records = records;
        _time = time;
    }

    /// <inheritdoc />
    public event EventHandler<HabitRecordEventArgs>? HabitCompleted;

    /// <inheritdoc />
    public event EventHandler<HabitRecordEventArgs>? CompletionRevoked;

    /// <inheritdoc />
    public event EventHandler<HabitRecordEventArgs>? ProgressChanged;

    /// <inheritdoc />
    public async Task<HabitRecord> MarkCompletedAsync(Guid habitId, DateOnly date)
    {
        Habit habit = _habits.GetById(habitId) ?? throw new NotFoundException("Звичку", habitId);
        HabitRecord record = habit.CreateRecord(date, _time.GetToday(), _time.GetUtcNow().UtcDateTime);

        if (_records.Exists(habitId, date))
        {
            throw new DuplicateRecordException(habitId, date);
        }

        await _records.AddAsync(record);

        var args = new HabitRecordEventArgs(habitId, date);
        HabitCompleted?.Invoke(this, args);
        ProgressChanged?.Invoke(this, args);
        return record;
    }

    /// <inheritdoc />
    public async Task<bool> UnmarkAsync(Guid habitId, DateOnly date)
    {
        bool removed = await _records.RemoveAsync(habitId, date);
        if (removed)
        {
            var args = new HabitRecordEventArgs(habitId, date);
            CompletionRevoked?.Invoke(this, args);
            ProgressChanged?.Invoke(this, args);
        }

        return removed;
    }

    /// <inheritdoc />
    public bool IsCompleted(Guid habitId, DateOnly date) => _records.Exists(habitId, date);

    /// <inheritdoc />
    public IReadOnlyList<HabitRecord> GetRecords(Guid habitId) => _records.GetByHabit(habitId);

    /// <inheritdoc />
    public IReadOnlyList<HabitDayStatus> GetDayStatuses(DateOnly date)
    {
        IEnumerable<Habit> active = _habits.GetAll().Where(habit => habit.Status == Domain.Enums.HabitStatus.Active);
        return HabitMetrics.GetDayStatuses(active, _records, date, _time.GetToday());
    }
}

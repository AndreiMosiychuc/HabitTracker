using System.Globalization;
using HabitTracker.Application.Events;
using HabitTracker.Application.Models;
using HabitTracker.Domain.Entities;
using HabitTracker.Domain.Enums;
using HabitTracker.Domain.Exceptions;
using HabitTracker.Domain.Repositories;

namespace HabitTracker.Application.Services;

/// <summary>Керування звичками. Залежить лише від інтерфейсів сховищ (DIP).</summary>
public sealed class HabitService : IHabitService
{
    private readonly IHabitRepository _habits;
    private readonly ICategoryRepository _categories;
    private readonly IHabitRecordRepository _records;
    private readonly TimeProvider _time;

    /// <summary>Створює сервіс.</summary>
    public HabitService(
        IHabitRepository habits,
        ICategoryRepository categories,
        IHabitRecordRepository records,
        TimeProvider time)
    {
        _habits = habits;
        _categories = categories;
        _records = records;
        _time = time;
    }

    /// <inheritdoc />
    public event EventHandler<HabitEventArgs>? HabitCreated;

    /// <inheritdoc />
    public event EventHandler<HabitEventArgs>? HabitUpdated;

    /// <inheritdoc />
    public event EventHandler<HabitEventArgs>? HabitDeleted;

    /// <inheritdoc />
    public IReadOnlyList<Habit> GetAll() => _habits.GetAll();

    /// <inheritdoc />
    public Habit? GetById(Guid id) => _habits.GetById(id);

    /// <inheritdoc />
    public async Task<Habit> CreateAsync(HabitInput input)
    {
        ArgumentNullException.ThrowIfNull(input);
        EnsureCategoryExists(input.CategoryId);

        var habit = new Habit(
            Guid.NewGuid(),
            input.Name,
            input.CategoryId,
            input.Schedule,
            input.StartDate,
            input.Description,
            HabitStatus.Active,
            _time.GetUtcNow().UtcDateTime);

        await _habits.AddAsync(habit);
        HabitCreated?.Invoke(this, new HabitEventArgs(habit));
        return habit;
    }

    /// <inheritdoc />
    public async Task UpdateAsync(Guid id, HabitInput input)
    {
        ArgumentNullException.ThrowIfNull(input);
        Habit habit = GetOrThrow(id);
        EnsureCategoryExists(input.CategoryId);

        IReadOnlyList<HabitRecord> records = _records.GetByHabit(id);
        if (records.Count > 0)
        {
            DateOnly firstRecord = records.Min(record => record.Date);
            if (input.StartDate > firstRecord)
            {
                throw new ValidationException(
                    nameof(HabitInput.StartDate),
                    "Дата початку не може бути пізнішою за першу відмітку виконання "
                    + $"({firstRecord.ToString("dd.MM.yyyy", CultureInfo.InvariantCulture)}).");
            }
        }

        habit.UpdateDetails(input.Name, input.Description, input.CategoryId, input.Schedule, input.StartDate);
        await PersistChangeAsync(habit);
        HabitUpdated?.Invoke(this, new HabitEventArgs(habit));
    }

    /// <inheritdoc />
    public async Task ArchiveAsync(Guid id)
    {
        Habit habit = GetOrThrow(id);
        habit.Archive();
        await PersistChangeAsync(habit);
        HabitUpdated?.Invoke(this, new HabitEventArgs(habit));
    }

    /// <inheritdoc />
    public async Task RestoreAsync(Guid id)
    {
        Habit habit = GetOrThrow(id);
        habit.Restore();
        await PersistChangeAsync(habit);
        HabitUpdated?.Invoke(this, new HabitEventArgs(habit));
    }

    /// <inheritdoc />
    public async Task DeleteAsync(Guid id)
    {
        Habit habit = GetOrThrow(id);

        // Спершу видаляємо звичку, потім записи: збій посередині залишить лише «осиротілі» записи,
        // які нікому не заважають, а не звичку, що втратила історію.
        await _habits.RemoveAsync(id);
        await _records.RemoveByHabitAsync(id);
        HabitDeleted?.Invoke(this, new HabitEventArgs(habit));
    }

    private Habit GetOrThrow(Guid id) =>
        _habits.GetById(id) ?? throw new NotFoundException("Звичку", id);

    private void EnsureCategoryExists(Guid categoryId)
    {
        if (categoryId == Guid.Empty)
        {
            throw new ValidationException(nameof(HabitInput.CategoryId), "Категорію не вибрано.");
        }

        if (_categories.GetById(categoryId) is null)
        {
            throw new NotFoundException("Категорію", categoryId);
        }
    }

    /// <summary>
    /// Зберігає змінену звичку. Сутність змінюється «на місці», тому за збою запису
    /// дані перезавантажуються з файлу, щоб пам'ять не розійшлася з диском.
    /// </summary>
    private async Task PersistChangeAsync(Habit habit)
    {
        try
        {
            await _habits.UpdateAsync(habit);
        }
        catch (StorageException)
        {
            await _habits.LoadAsync();
            throw;
        }
    }
}

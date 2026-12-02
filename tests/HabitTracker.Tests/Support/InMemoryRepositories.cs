using HabitTracker.Domain.Common;
using HabitTracker.Domain.Entities;
using HabitTracker.Domain.Exceptions;
using HabitTracker.Domain.Repositories;

namespace HabitTracker.Tests.Support;

/// <summary>
/// Сховище в пам'яті для тестів сервісів. <see cref="FailWith"/> імітує збій запису.
/// Доводить, що сервіси залежать від інтерфейсів, а не від JSON (DIP).
/// </summary>
internal class InMemoryRepository<T> : IRepository<T>
    where T : IEntity
{
    protected List<T> Items { get; } = new();

    /// <summary>Якщо задано, кожна змінювальна операція кидає цей виняток.</summary>
    public Exception? FailWith { get; set; }

    public Task LoadAsync() => Task.CompletedTask;

    public IReadOnlyList<T> GetAll() => Items.ToArray();

    public T? GetById(Guid id) => Items.FirstOrDefault(item => item.Id == id);

    public virtual Task AddAsync(T item)
    {
        ThrowIfFailing();
        Items.Add(item);
        return Task.CompletedTask;
    }

    public Task UpdateAsync(T item)
    {
        ThrowIfFailing();
        int index = Items.FindIndex(existing => existing.Id == item.Id);
        if (index < 0)
        {
            throw new NotFoundException("Елемент", item.Id);
        }

        Items[index] = item;
        return Task.CompletedTask;
    }

    public Task<bool> RemoveAsync(Guid id)
    {
        ThrowIfFailing();
        return Task.FromResult(Items.RemoveAll(item => item.Id == id) > 0);
    }

    /// <summary>Додає елемент напряму, обминаючи перевірки (для підготовки даних тесту).</summary>
    public void Seed(T item) => Items.Add(item);

    protected void ThrowIfFailing()
    {
        if (FailWith is not null)
        {
            throw FailWith;
        }
    }
}

internal sealed class InMemoryHabitRepository : InMemoryRepository<Habit>, IHabitRepository
{
}

internal sealed class InMemoryCategoryRepository : InMemoryRepository<Category>, ICategoryRepository
{
    public Category? FindByName(string name) =>
        Items.FirstOrDefault(category => string.Equals(category.Name, name, StringComparison.OrdinalIgnoreCase));
}

internal sealed class InMemoryRecordRepository : InMemoryRepository<HabitRecord>, IHabitRecordRepository
{
    public override Task AddAsync(HabitRecord item)
    {
        ThrowIfFailing();
        if (Exists(item.HabitId, item.Date))
        {
            throw new DuplicateRecordException(item.HabitId, item.Date);
        }

        Items.Add(item);
        return Task.CompletedTask;
    }

    public bool Exists(Guid habitId, DateOnly date) =>
        Items.Any(record => record.HabitId == habitId && record.Date == date);

    public IReadOnlyList<HabitRecord> GetByHabit(Guid habitId) =>
        Items.Where(record => record.HabitId == habitId).ToArray();

    public IReadOnlyList<HabitRecord> GetByDate(DateOnly date) =>
        Items.Where(record => record.Date == date).ToArray();

    public Task<int> RemoveByHabitAsync(Guid habitId)
    {
        ThrowIfFailing();
        return Task.FromResult(Items.RemoveAll(record => record.HabitId == habitId));
    }

    public Task<bool> RemoveAsync(Guid habitId, DateOnly date)
    {
        ThrowIfFailing();
        return Task.FromResult(Items.RemoveAll(record => record.HabitId == habitId && record.Date == date) > 0);
    }
}

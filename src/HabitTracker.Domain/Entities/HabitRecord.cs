using HabitTracker.Domain.Common;
using HabitTracker.Domain.Exceptions;

namespace HabitTracker.Domain.Entities;

/// <summary>
/// Запис виконання звички за одну дату. Незмінний: існування запису означає «виконано»,
/// скасування відмітки — це видалення запису. Правила щодо дати перевіряє <see cref="Habit.CreateRecord"/>,
/// унікальність пари (звичка, дата) — сервіс і репозиторій.
/// </summary>
public sealed class HabitRecord : IEntity
{
    /// <summary>Створює новий запис виконання з новим ідентифікатором.</summary>
    /// <param name="habitId">Ідентифікатор звички.</param>
    /// <param name="date">Дата, за яку звичку виконано.</param>
    /// <param name="completedAtUtc">Момент відмітки, час у UTC.</param>
    /// <exception cref="ValidationException">Порожній ідентифікатор звички або час не в UTC.</exception>
    public HabitRecord(Guid habitId, DateOnly date, DateTime completedAtUtc)
        : this(Guid.NewGuid(), habitId, date, completedAtUtc)
    {
    }

    /// <summary>Відновлює запис зі сховища з наявним ідентифікатором; дані проходять ту саму валідацію.</summary>
    /// <param name="id">Ідентифікатор запису.</param>
    /// <param name="habitId">Ідентифікатор звички.</param>
    /// <param name="date">Дата, за яку звичку виконано.</param>
    /// <param name="completedAtUtc">Момент відмітки, час у UTC.</param>
    /// <exception cref="ValidationException">Порожній ідентифікатор або час не в UTC.</exception>
    public HabitRecord(Guid id, Guid habitId, DateOnly date, DateTime completedAtUtc)
    {
        Id = Guard.RequireId(id, nameof(Id), "Ідентифікатор");
        HabitId = Guard.RequireId(habitId, nameof(HabitId), "Звичка");
        Date = date;
        CompletedAtUtc = Guard.RequireUtc(completedAtUtc, nameof(CompletedAtUtc), "Час відмітки");
    }

    /// <inheritdoc />
    public Guid Id { get; }

    /// <summary>Ідентифікатор звички, до якої належить запис.</summary>
    public Guid HabitId { get; }

    /// <summary>Календарна дата, за яку звичку виконано.</summary>
    public DateOnly Date { get; }

    /// <summary>Момент, коли відмітку створено (UTC).</summary>
    public DateTime CompletedAtUtc { get; }
}

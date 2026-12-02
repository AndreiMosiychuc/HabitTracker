using HabitTracker.Application.Events;
using HabitTracker.Application.Models;
using HabitTracker.Domain.Entities;

namespace HabitTracker.Application.Services;

/// <summary>Облік виконання звичок.</summary>
public interface ICompletionService
{
    /// <summary>Виконання відмічено.</summary>
    event EventHandler<HabitRecordEventArgs>? HabitCompleted;

    /// <summary>Відмітку скасовано.</summary>
    event EventHandler<HabitRecordEventArgs>? CompletionRevoked;

    /// <summary>Прогрес змінився (після відмітки чи її скасування).</summary>
    event EventHandler<HabitRecordEventArgs>? ProgressChanged;

    /// <summary>Відмічає виконання звички за дату.</summary>
    /// <exception cref="Domain.Exceptions.DuplicateRecordException">Відмітка вже існує.</exception>
    Task<HabitRecord> MarkCompletedAsync(Guid habitId, DateOnly date);

    /// <summary>Скасовує відмітку; повертає <c>false</c>, якщо її не було (це не помилка).</summary>
    Task<bool> UnmarkAsync(Guid habitId, DateOnly date);

    /// <summary>Чи відмічено виконання звички за дату.</summary>
    bool IsCompleted(Guid habitId, DateOnly date);

    /// <summary>Усі записи виконання звички.</summary>
    IReadOnlyList<HabitRecord> GetRecords(Guid habitId);

    /// <summary>Заплановані на дату активні звички зі статусами.</summary>
    IReadOnlyList<HabitDayStatus> GetDayStatuses(DateOnly date);
}

using System.Globalization;

namespace HabitTracker.Domain.Exceptions;

/// <summary>Виняток спроби створити другий запис виконання однієї звички за ту саму дату.</summary>
public class DuplicateRecordException : DomainException
{
    /// <summary>Створює виняток дубліката запису виконання.</summary>
    /// <param name="habitId">Ідентифікатор звички.</param>
    /// <param name="date">Дата, за яку запис уже існує.</param>
    public DuplicateRecordException(Guid habitId, DateOnly date)
        : base($"Звичку вже відмічено виконаною за {date.ToString("dd.MM.yyyy", CultureInfo.InvariantCulture)}.")
    {
        HabitId = habitId;
        Date = date;
    }

    /// <summary>Ідентифікатор звички.</summary>
    public Guid HabitId { get; }

    /// <summary>Дата, за яку запис уже існує.</summary>
    public DateOnly Date { get; }
}

namespace HabitTracker.Application.Events;

/// <summary>Дані події про відмітку або скасування виконання звички.</summary>
public sealed class HabitRecordEventArgs : EventArgs
{
    /// <summary>Створює дані події.</summary>
    /// <param name="habitId">Ідентифікатор звички.</param>
    /// <param name="date">Дата, якої стосується відмітка.</param>
    public HabitRecordEventArgs(Guid habitId, DateOnly date)
    {
        HabitId = habitId;
        Date = date;
    }

    /// <summary>Ідентифікатор звички.</summary>
    public Guid HabitId { get; }

    /// <summary>Дата, якої стосується відмітка.</summary>
    public DateOnly Date { get; }
}

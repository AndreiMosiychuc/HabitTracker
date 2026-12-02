using HabitTracker.Domain.Entities;

namespace HabitTracker.Application.Events;

/// <summary>Дані події про зміну звички (створення, оновлення, архівацію, видалення).</summary>
public sealed class HabitEventArgs : EventArgs
{
    /// <summary>Створює дані події.</summary>
    /// <param name="habit">Звичка, якої стосується подія.</param>
    public HabitEventArgs(Habit habit)
    {
        Habit = habit ?? throw new ArgumentNullException(nameof(habit));
    }

    /// <summary>Звичка, якої стосується подія.</summary>
    public Habit Habit { get; }
}

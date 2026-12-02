namespace HabitTracker.Domain.Enums;

/// <summary>Стан звички на конкретну дату.</summary>
public enum DayStatus
{
    /// <summary>У цей день звичку не заплановано (за розкладом або до дати початку).</summary>
    NotScheduled = 0,

    /// <summary>Запланований день у майбутньому.</summary>
    Upcoming = 1,

    /// <summary>Сьогоднішній запланований день без відмітки: ще не пропуск.</summary>
    Pending = 2,

    /// <summary>Запланований день, звичку виконано.</summary>
    Completed = 3,

    /// <summary>Минулий запланований день без відмітки виконання.</summary>
    Missed = 4
}

namespace HabitTracker.Domain.Scheduling;

/// <summary>Розклад «щодня»: звичка запланована на кожен день.</summary>
public sealed class DailySchedule : HabitSchedule
{
    /// <inheritdoc />
    public override string Description => "Щодня";

    /// <inheritdoc />
    public override bool IsScheduledOn(DateOnly date) => true;

    /// <inheritdoc />
    public override bool Equals(HabitSchedule? other) => other is DailySchedule;

    /// <inheritdoc />
    public override int GetHashCode() => typeof(DailySchedule).GetHashCode();
}

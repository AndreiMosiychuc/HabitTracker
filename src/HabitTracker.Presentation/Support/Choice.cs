namespace HabitTracker.Presentation.Support;

/// <summary>Елемент випадного списку: підпис для користувача й значення.</summary>
public sealed record Choice<T>(string Title, T Value)
{
    /// <inheritdoc />
    public override string ToString() => Title;
}

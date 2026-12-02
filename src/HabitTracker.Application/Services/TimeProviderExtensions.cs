namespace HabitTracker.Application.Services;

/// <summary>Допоміжні методи для <see cref="TimeProvider"/>.</summary>
internal static class TimeProviderExtensions
{
    /// <summary>Поточна календарна дата за локальним часом (BR-13).</summary>
    public static DateOnly GetToday(this TimeProvider provider) =>
        DateOnly.FromDateTime(provider.GetLocalNow().DateTime);
}

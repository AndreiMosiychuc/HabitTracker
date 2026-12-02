namespace HabitTracker.Tests.Support;

/// <summary>Годинник для тестів: фіксований момент і часовий пояс UTC, щоб «сьогодні» не залежало від ПК.</summary>
internal sealed class TestTimeProvider : TimeProvider
{
    private DateTimeOffset _utcNow;

    /// <summary>Створює годинник, що показує указану дату (опівдні).</summary>
    public TestTimeProvider(DateOnly today)
    {
        SetToday(today);
    }

    /// <inheritdoc />
    public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;

    /// <inheritdoc />
    public override DateTimeOffset GetUtcNow() => _utcNow;

    /// <summary>Переводить годинник на іншу дату.</summary>
    public void SetToday(DateOnly today) =>
        _utcNow = new DateTimeOffset(today.ToDateTime(new TimeOnly(12, 0)), TimeSpan.Zero);
}

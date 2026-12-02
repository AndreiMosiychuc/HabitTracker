namespace HabitTracker.Application.Abstractions;

/// <summary>Журнал, який нічого не записує. Використовується за замовчуванням і в тестах.</summary>
public sealed class NullAppLogger : IAppLogger
{
    /// <summary>Єдиний екземпляр.</summary>
    public static NullAppLogger Instance { get; } = new();

    private NullAppLogger()
    {
    }

    /// <inheritdoc />
    public void Info(string message)
    {
    }

    /// <inheritdoc />
    public void Warning(string message)
    {
    }

    /// <inheritdoc />
    public void Error(string message, Exception? exception = null)
    {
    }
}

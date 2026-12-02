namespace HabitTracker.Application.Abstractions;

/// <summary>Журнал подій застосунку.</summary>
public interface IAppLogger
{
    /// <summary>Записує інформаційне повідомлення.</summary>
    void Info(string message);

    /// <summary>Записує попередження.</summary>
    void Warning(string message);

    /// <summary>Записує помилку разом із винятком.</summary>
    void Error(string message, Exception? exception = null);
}

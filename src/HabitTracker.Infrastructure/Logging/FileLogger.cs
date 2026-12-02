using System.Diagnostics;
using System.Globalization;
using System.Text;
using HabitTracker.Application.Abstractions;

namespace HabitTracker.Infrastructure.Logging;

/// <summary>
/// Журнал у текстовому файлі. Збій самого журналювання ніколи не перериває роботу застосунку:
/// він лише виводиться в налагоджувальний вивід.
/// </summary>
public sealed class FileLogger : IAppLogger
{
    private readonly string _filePath;
    private readonly TimeProvider _time;
    private readonly object _lock = new();

    /// <summary>Створює журнал.</summary>
    /// <param name="filePath">Шлях до файлу журналу.</param>
    /// <param name="timeProvider">Джерело часу (за замовчуванням системне).</param>
    public FileLogger(string filePath, TimeProvider? timeProvider = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);
        _filePath = filePath;
        _time = timeProvider ?? TimeProvider.System;
    }

    /// <inheritdoc />
    public void Info(string message) => Write("INFO", message, null);

    /// <inheritdoc />
    public void Warning(string message) => Write("WARN", message, null);

    /// <inheritdoc />
    public void Error(string message, Exception? exception = null) => Write("ERROR", message, exception);

    private void Write(string level, string message, Exception? exception)
    {
        var line = new StringBuilder()
            .Append(_time.GetLocalNow().ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture))
            .Append(" [").Append(level).Append("] ")
            .Append(message);

        if (exception is not null)
        {
            line.AppendLine().Append(exception);
        }

        line.AppendLine();

        try
        {
            string? directory = Path.GetDirectoryName(_filePath);
            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
            }

            lock (_lock)
            {
                File.AppendAllText(_filePath, line.ToString(), Encoding.UTF8);
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Debug.WriteLine($"Не вдалося записати в журнал {_filePath}: {ex.Message}");
        }
    }
}

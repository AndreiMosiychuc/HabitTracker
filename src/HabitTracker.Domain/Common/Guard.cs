using HabitTracker.Domain.Exceptions;

namespace HabitTracker.Domain.Common;

/// <summary>
/// Спільні перевірки вхідних даних для сутностей Domain.
/// Існує, щоб правила валідації не дублювалися в кожному конструкторі.
/// </summary>
internal static class Guard
{
    /// <summary>Перевіряє обов'язковий текст, обрізає зайві пробіли й контролює довжину.</summary>
    public static string RequireText(string? value, string propertyName, string displayName, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ValidationException(propertyName, $"Поле «{displayName}» є обов'язковим.");
        }

        string trimmed = value.Trim();
        if (trimmed.Length > maxLength)
        {
            throw new ValidationException(
                propertyName, $"Поле «{displayName}» не може бути довшим за {maxLength} символів.");
        }

        return trimmed;
    }

    /// <summary>Перевіряє необов'язковий текст: порожній рядок перетворюється на <c>null</c>.</summary>
    public static string? OptionalText(string? value, string propertyName, string displayName, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        string trimmed = value.Trim();
        if (trimmed.Length > maxLength)
        {
            throw new ValidationException(
                propertyName, $"Поле «{displayName}» не може бути довшим за {maxLength} символів.");
        }

        return trimmed;
    }

    /// <summary>Перевіряє, що ідентифікатор не порожній.</summary>
    public static Guid RequireId(Guid value, string propertyName, string displayName)
    {
        if (value == Guid.Empty)
        {
            throw new ValidationException(propertyName, $"Поле «{displayName}» не вказано.");
        }

        return value;
    }

    /// <summary>Перевіряє, що об'єкт не дорівнює <c>null</c>.</summary>
    public static T RequireNotNull<T>(T? value, string propertyName, string displayName)
        where T : class
    {
        if (value is null)
        {
            throw new ValidationException(propertyName, $"Поле «{displayName}» не вказано.");
        }

        return value;
    }

    /// <summary>Перевіряє, що час має ознаку UTC.</summary>
    public static DateTime RequireUtc(DateTime value, string propertyName, string displayName)
    {
        if (value.Kind != DateTimeKind.Utc)
        {
            throw new ValidationException(propertyName, $"Поле «{displayName}» має бути в UTC.");
        }

        return value;
    }
}

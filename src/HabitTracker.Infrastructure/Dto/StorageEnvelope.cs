namespace HabitTracker.Infrastructure.Dto;

/// <summary>
/// Обгортка файлу даних: версія формату та список елементів.
/// Версія дозволяє в майбутньому змінити формат і розпізнати файли, яких поточний застосунок не підтримує.
/// </summary>
/// <typeparam name="TDto">Тип елемента файлу.</typeparam>
public sealed class StorageEnvelope<TDto>
{
    /// <summary>Поточна версія формату файлів.</summary>
    public const int CurrentVersion = 1;

    /// <summary>Версія формату файлу.</summary>
    public int Version { get; set; } = CurrentVersion;

    /// <summary>Елементи файлу; <c>null</c> означає пошкоджений файл.</summary>
    public List<TDto>? Items { get; set; } = new();
}

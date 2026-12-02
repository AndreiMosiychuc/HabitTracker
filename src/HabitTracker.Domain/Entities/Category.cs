using HabitTracker.Domain.Common;
using HabitTracker.Domain.Exceptions;

namespace HabitTracker.Domain.Entities;

/// <summary>
/// Категорія звичок: користувацька мітка для групування й фільтрації.
/// Унікальність назви та заборона видалення використовуваної категорії перевіряє сервіс,
/// бо для цього потрібні дані інших сховищ.
/// </summary>
public sealed class Category : IEntity
{
    /// <summary>Максимальна довжина назви категорії.</summary>
    public const int MaxNameLength = 50;

    /// <summary>Колір за замовчуванням у форматі #RRGGBB.</summary>
    public const string DefaultColor = "#4C8BF5";

    /// <summary>Створює нову категорію з новим ідентифікатором.</summary>
    /// <param name="name">Назва (1–50 символів після обрізання пробілів).</param>
    /// <param name="colorHex">Колір у форматі #RRGGBB.</param>
    /// <exception cref="ValidationException">Некоректна назва або колір.</exception>
    public Category(string name, string colorHex = DefaultColor)
        : this(Guid.NewGuid(), name, colorHex)
    {
    }

    /// <summary>Відновлює категорію зі сховища з наявним ідентифікатором; дані проходять ту саму валідацію.</summary>
    /// <param name="id">Ідентифікатор.</param>
    /// <param name="name">Назва.</param>
    /// <param name="colorHex">Колір у форматі #RRGGBB.</param>
    /// <exception cref="ValidationException">Некоректний ідентифікатор, назва або колір.</exception>
    public Category(Guid id, string name, string colorHex)
    {
        Id = Guard.RequireId(id, nameof(Id), "Ідентифікатор");
        Name = Guard.RequireText(name, nameof(Name), "Назва", MaxNameLength);
        ColorHex = RequireColor(colorHex);
    }

    /// <inheritdoc />
    public Guid Id { get; }

    /// <summary>Назва категорії.</summary>
    public string Name { get; private set; }

    /// <summary>Колір категорії у форматі #RRGGBB.</summary>
    public string ColorHex { get; private set; }

    /// <summary>Змінює назву категорії.</summary>
    /// <exception cref="ValidationException">Некоректна назва; об'єкт не змінюється.</exception>
    public void Rename(string name) =>
        Name = Guard.RequireText(name, nameof(Name), "Назва", MaxNameLength);

    /// <summary>Змінює колір категорії.</summary>
    /// <exception cref="ValidationException">Некоректний колір; об'єкт не змінюється.</exception>
    public void ChangeColor(string colorHex) => ColorHex = RequireColor(colorHex);

    private static string RequireColor(string? colorHex)
    {
        string? value = colorHex?.Trim();
        bool isValid = value is { Length: 7 }
            && value[0] == '#'
            && value.Skip(1).All(Uri.IsHexDigit);

        if (!isValid)
        {
            throw new ValidationException(
                nameof(ColorHex), "Колір має бути у форматі #RRGGBB, наприклад #4C8BF5.");
        }

        return value!;
    }
}

using HabitTracker.Domain.Entities;

namespace HabitTracker.Application.Services;

/// <summary>Керування категоріями звичок.</summary>
public interface ICategoryService
{
    /// <summary>Список категорій змінився (створення, редагування, видалення).</summary>
    event EventHandler? CategoriesChanged;

    /// <summary>Усі категорії.</summary>
    IReadOnlyList<Category> GetAll();

    /// <summary>Створює категорію; назва має бути унікальною без урахування регістру.</summary>
    Task<Category> CreateAsync(string name, string colorHex = Category.DefaultColor);

    /// <summary>Змінює назву й колір категорії.</summary>
    Task UpdateAsync(Guid id, string name, string colorHex);

    /// <summary>Видаляє категорію, якщо до неї не прив'язано звичок.</summary>
    Task DeleteAsync(Guid id);

    /// <summary>Створює типові категорії, якщо список порожній (перший запуск).</summary>
    Task EnsureDefaultCategoriesAsync();
}

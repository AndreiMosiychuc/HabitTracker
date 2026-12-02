using HabitTracker.Application.Services;
using HabitTracker.Domain.Entities;

namespace HabitTracker.Presentation.ViewModels;

/// <summary>Рядок списку категорій.</summary>
public sealed record CategoryRow(Guid Id, string Name, string ColorHex, int HabitCount);

/// <summary>Дані екрана «Категорії».</summary>
public sealed class CategoriesViewModel
{
    private readonly ICategoryService _categories;
    private readonly IHabitService _habits;

    /// <summary>Створює CategoriesViewModel із потрібними залежностями.</summary>
    public CategoriesViewModel(ICategoryService categories, IHabitService habits)
    {
        _categories = categories ?? throw new ArgumentNullException(nameof(categories));
        _habits = habits ?? throw new ArgumentNullException(nameof(habits));
    }

    /// <summary>Категорії з кількістю звичок.</summary>
    public IReadOnlyList<CategoryRow> Rows { get; private set; } = Array.Empty<CategoryRow>();

    /// <summary>Перечитує список.</summary>
    public void Refresh()
    {
        IReadOnlyList<Habit> habits = _habits.GetAll();
        Rows = _categories.GetAll()
            .OrderBy(category => category.Name, StringComparer.CurrentCultureIgnoreCase)
            .Select(category => new CategoryRow(
                category.Id,
                category.Name,
                category.ColorHex,
                habits.Count(habit => habit.CategoryId == category.Id)))
            .ToList();
    }

    /// <summary>Створює категорію.</summary>
    public async Task CreateAsync(string name, string colorHex)
    {
        await _categories.CreateAsync(name, colorHex);
        Refresh();
    }

    /// <summary>Змінює назву й колір категорії.</summary>
    public async Task UpdateAsync(Guid id, string name, string colorHex)
    {
        await _categories.UpdateAsync(id, name, colorHex);
        Refresh();
    }

    /// <summary>Видаляє категорію (сервіс відмовить, якщо вона використовується).</summary>
    public async Task DeleteAsync(Guid id)
    {
        await _categories.DeleteAsync(id);
        Refresh();
    }
}

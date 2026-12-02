using HabitTracker.Domain.Entities;
using HabitTracker.Domain.Exceptions;
using HabitTracker.Domain.Repositories;

namespace HabitTracker.Application.Services;

/// <summary>Керування категоріями: унікальність назв і заборона видалення використовуваних категорій.</summary>
public sealed class CategoryService : ICategoryService
{
    private static readonly (string Name, string Color)[] DefaultCategories =
    {
        ("Здоров'я", "#43A047"),
        ("Спорт", "#E53935"),
        ("Навчання", "#1E88E5"),
        ("Саморозвиток", "#8E24AA"),
        ("Продуктивність", "#FB8C00")
    };

    private readonly ICategoryRepository _categories;
    private readonly IHabitRepository _habits;

    /// <summary>Створює сервіс.</summary>
    public CategoryService(ICategoryRepository categories, IHabitRepository habits)
    {
        _categories = categories;
        _habits = habits;
    }

    /// <inheritdoc />
    public event EventHandler? CategoriesChanged;

    /// <inheritdoc />
    public IReadOnlyList<Category> GetAll() => _categories.GetAll();

    /// <inheritdoc />
    public async Task<Category> CreateAsync(string name, string colorHex = Category.DefaultColor)
    {
        var category = new Category(name, colorHex);
        EnsureNameIsFree(category.Name, category.Id);

        await _categories.AddAsync(category);
        CategoriesChanged?.Invoke(this, EventArgs.Empty);
        return category;
    }

    /// <inheritdoc />
    public async Task UpdateAsync(Guid id, string name, string colorHex)
    {
        Category category = _categories.GetById(id) ?? throw new NotFoundException("Категорію", id);

        // Тимчасовий об'єкт перевіряє обидва значення до зміни, тож категорія не опиниться в проміжному стані.
        var validated = new Category(id, name, colorHex);
        EnsureNameIsFree(validated.Name, id);

        category.Rename(validated.Name);
        category.ChangeColor(validated.ColorHex);

        try
        {
            await _categories.UpdateAsync(category);
        }
        catch (StorageException)
        {
            await _categories.LoadAsync();
            throw;
        }

        CategoriesChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <inheritdoc />
    public async Task DeleteAsync(Guid id)
    {
        _ = _categories.GetById(id) ?? throw new NotFoundException("Категорію", id);

        int habitCount = _habits.GetAll().Count(habit => habit.CategoryId == id);
        if (habitCount > 0)
        {
            throw new CategoryInUseException(id, habitCount);
        }

        await _categories.RemoveAsync(id);
        CategoriesChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <inheritdoc />
    public async Task EnsureDefaultCategoriesAsync()
    {
        if (_categories.GetAll().Count > 0)
        {
            return;
        }

        foreach ((string name, string color) in DefaultCategories)
        {
            await _categories.AddAsync(new Category(name, color));
        }

        CategoriesChanged?.Invoke(this, EventArgs.Empty);
    }

    private void EnsureNameIsFree(string name, Guid ownId)
    {
        Category? existing = _categories.FindByName(name);
        if (existing is not null && existing.Id != ownId)
        {
            throw new ValidationException(nameof(Category.Name), "Категорія з такою назвою вже існує.");
        }
    }
}

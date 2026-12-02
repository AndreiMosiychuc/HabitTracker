using HabitTracker.Application.Abstractions;
using HabitTracker.Domain.Entities;
using HabitTracker.Domain.Repositories;
using HabitTracker.Infrastructure.Dto;
using HabitTracker.Infrastructure.Mapping;
using HabitTracker.Infrastructure.Storage;

namespace HabitTracker.Infrastructure.Repositories;

/// <summary>JSON-сховище категорій (<c>categories.json</c>).</summary>
public sealed class JsonCategoryRepository : JsonRepositoryBase<Category, CategoryDto>, ICategoryRepository
{
    /// <summary>Створює репозиторій категорій.</summary>
    public JsonCategoryRepository(
        JsonFileStore store,
        string filePath,
        IAppLogger? logger = null,
        bool quarantineCorruptFiles = true)
        : base(store, filePath, logger, quarantineCorruptFiles)
    {
    }

    /// <inheritdoc />
    protected override string EntityDisplayName => "Категорія";

    /// <inheritdoc />
    public Category? FindByName(string name)
    {
        string? trimmed = name?.Trim();
        return string.IsNullOrEmpty(trimmed)
            ? null
            : CurrentItems.FirstOrDefault(category =>
                string.Equals(category.Name, trimmed, StringComparison.OrdinalIgnoreCase));
    }

    /// <inheritdoc />
    protected override CategoryDto ToDto(Category entity) => CategoryMapper.ToDto(entity);

    /// <inheritdoc />
    protected override Category ToEntity(CategoryDto dto) => CategoryMapper.ToEntity(dto);
}

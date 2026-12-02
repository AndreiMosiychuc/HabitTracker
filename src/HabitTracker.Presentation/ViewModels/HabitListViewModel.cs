using HabitTracker.Application.Models;
using HabitTracker.Application.Services;
using HabitTracker.Domain.Entities;
using HabitTracker.Domain.Enums;

namespace HabitTracker.Presentation.ViewModels;

/// <summary>Дані екрана «Мої звички»: параметри пошуку/фільтра/сортування, результат і дії над звичкою.</summary>
public sealed class HabitListViewModel
{
    /// <summary>Варіанти сортування для випадного списку.</summary>
    public static IReadOnlyList<(HabitSortField Field, string Title)> SortOptions { get; } = new[]
    {
        (HabitSortField.Name, "За назвою"),
        (HabitSortField.CreatedAt, "За датою створення"),
        (HabitSortField.CurrentStreak, "За поточною серією"),
        (HabitSortField.BestStreak, "За найкращою серією"),
        (HabitSortField.CompletionRate, "За відсотком виконання")
    };

    private readonly IHabitQueryService _query;
    private readonly IHabitService _habits;
    private readonly ICategoryService _categories;

    /// <summary>Створює HabitListViewModel із потрібними залежностями.</summary>
    public HabitListViewModel(IHabitQueryService query, IHabitService habits, ICategoryService categories)
    {
        _query = query ?? throw new ArgumentNullException(nameof(query));
        _habits = habits ?? throw new ArgumentNullException(nameof(habits));
        _categories = categories ?? throw new ArgumentNullException(nameof(categories));
    }

    /// <summary>Текст пошуку за назвою.</summary>
    public string? SearchText { get; set; }

    /// <summary>Фільтр за категорією (null — усі).</summary>
    public Guid? CategoryId { get; set; }

    /// <summary>Фільтр за статусом (за замовчуванням — активні).</summary>
    public HabitStatus? Status { get; set; } = HabitStatus.Active;

    /// <summary>Поле сортування.</summary>
    public HabitSortField SortBy { get; set; } = HabitSortField.Name;

    /// <summary>Сортування за спаданням.</summary>
    public bool Descending { get; set; }

    /// <summary>Результат останнього пошуку.</summary>
    public IReadOnlyList<HabitOverview> Items { get; private set; } = Array.Empty<HabitOverview>();

    /// <summary>Усі категорії (для фільтра).</summary>
    public IReadOnlyList<Category> Categories => _categories.GetAll();

    /// <summary>Виконує пошук із поточними параметрами.</summary>
    public void Refresh() =>
        Items = _query.Search(new HabitQuery(SearchText, CategoryId, Status, SortBy, Descending));

    /// <summary>Архівує звичку й оновлює список.</summary>
    public async Task ArchiveAsync(Guid id)
    {
        await _habits.ArchiveAsync(id);
        Refresh();
    }

    /// <summary>Відновлює звичку з архіву й оновлює список.</summary>
    public async Task RestoreAsync(Guid id)
    {
        await _habits.RestoreAsync(id);
        Refresh();
    }

    /// <summary>Видаляє звичку з усією історією й оновлює список.</summary>
    public async Task DeleteAsync(Guid id)
    {
        await _habits.DeleteAsync(id);
        Refresh();
    }
}

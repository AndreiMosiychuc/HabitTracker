using HabitTracker.Domain.Enums;

namespace HabitTracker.Application.Models;

/// <summary>
/// Критерії пошуку, фільтрації й сортування звичок. Порожнє значення критерію означає «без обмеження»;
/// зокрема <see cref="Status"/> = <c>null</c> — усі звички (значення «Активні» за замовчуванням підставляє інтерфейс).
/// </summary>
/// <param name="SearchText">Фрагмент назви (без урахування регістру).</param>
/// <param name="CategoryId">Фільтр за категорією.</param>
/// <param name="Status">Фільтр за статусом.</param>
/// <param name="SortBy">Поле сортування.</param>
/// <param name="Descending">Сортувати за спаданням.</param>
public sealed record HabitQuery(
    string? SearchText = null,
    Guid? CategoryId = null,
    HabitStatus? Status = null,
    HabitSortField SortBy = HabitSortField.Name,
    bool Descending = false);

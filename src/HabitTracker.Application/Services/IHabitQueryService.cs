using HabitTracker.Application.Models;

namespace HabitTracker.Application.Services;

/// <summary>Пошук, фільтрація та сортування звичок.</summary>
public interface IHabitQueryService
{
    /// <summary>Повертає звички за критеріями з обчисленими показниками прогресу.</summary>
    IReadOnlyList<HabitOverview> Search(HabitQuery query);
}

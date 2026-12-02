using HabitTracker.Domain.Scheduling;

namespace HabitTracker.Application.Models;

/// <summary>Вхідні дані створення й редагування звички; уникає довгих списків параметрів.</summary>
/// <param name="Name">Назва.</param>
/// <param name="Description">Опис (необов'язковий).</param>
/// <param name="CategoryId">Ідентифікатор категорії.</param>
/// <param name="Schedule">Розклад.</param>
/// <param name="StartDate">Дата початку.</param>
public sealed record HabitInput(
    string Name,
    string? Description,
    Guid CategoryId,
    HabitSchedule Schedule,
    DateOnly StartDate);

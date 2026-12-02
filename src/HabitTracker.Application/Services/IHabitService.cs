using HabitTracker.Application.Events;
using HabitTracker.Application.Models;
using HabitTracker.Domain.Entities;

namespace HabitTracker.Application.Services;

/// <summary>Керування звичками: створення, редагування, архівація, видалення.</summary>
public interface IHabitService
{
    /// <summary>Звичку створено.</summary>
    event EventHandler<HabitEventArgs>? HabitCreated;

    /// <summary>Звичку змінено, заархівовано або відновлено.</summary>
    event EventHandler<HabitEventArgs>? HabitUpdated;

    /// <summary>Звичку видалено разом з історією виконання.</summary>
    event EventHandler<HabitEventArgs>? HabitDeleted;

    /// <summary>Усі звички (активні й заархівовані).</summary>
    IReadOnlyList<Habit> GetAll();

    /// <summary>Звичка за ідентифікатором або <c>null</c>.</summary>
    Habit? GetById(Guid id);

    /// <summary>Створює звичку.</summary>
    Task<Habit> CreateAsync(HabitInput input);

    /// <summary>Змінює звичку (зміна розкладу чи дати початку діє на всю історію).</summary>
    Task UpdateAsync(Guid id, HabitInput input);

    /// <summary>Архівує звичку.</summary>
    Task ArchiveAsync(Guid id);

    /// <summary>Відновлює звичку з архіву.</summary>
    Task RestoreAsync(Guid id);

    /// <summary>Видаляє звичку та всі її записи виконання.</summary>
    Task DeleteAsync(Guid id);
}

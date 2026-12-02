using HabitTracker.Application.Models;
using HabitTracker.Application.Services;
using HabitTracker.Domain.Entities;
using HabitTracker.Domain.Scheduling;

namespace HabitTracker.Presentation.ViewModels;

/// <summary>
/// Дані форми створення/редагування звички. Сама не перевіряє правила: збирає <see cref="HabitInput"/>,
/// а валідацію виконує доменний шар (виняток ValidationException містить ім'я поля для підсвічування).
/// </summary>
public sealed class HabitEditViewModel
{
    private readonly IHabitService _habits;

    private HabitEditViewModel(IHabitService habits, Guid? habitId)
    {
        _habits = habits ?? throw new ArgumentNullException(nameof(habits));
        HabitId = habitId;
    }

    /// <summary>Ідентифікатор редагованої звички; null — створення нової.</summary>
    public Guid? HabitId { get; }

    /// <summary>Чи створюється нова звичка.</summary>
    public bool IsNew => HabitId is null;

    /// <summary>Назва.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Опис.</summary>
    public string? Description { get; set; }

    /// <summary>Вибрана категорія.</summary>
    public Guid CategoryId { get; set; }

    /// <summary>Щоденний розклад (інакше — вибрані дні).</summary>
    public bool IsDaily { get; set; } = true;

    /// <summary>Вибрані дні тижня для розкладу «за днями».</summary>
    public HashSet<DayOfWeek> Days { get; } = new();

    /// <summary>Дата початку формування.</summary>
    public DateOnly StartDate { get; set; }

    /// <summary>Нова звичка з типовими значеннями.</summary>
    public static HabitEditViewModel ForNew(IHabitService habits, DateOnly today, Guid defaultCategoryId) =>
        new(habits, null) { StartDate = today, CategoryId = defaultCategoryId };

    /// <summary>Редагування наявної звички.</summary>
    public static HabitEditViewModel ForExisting(IHabitService habits, Habit habit)
    {
        ArgumentNullException.ThrowIfNull(habit);
        var model = new HabitEditViewModel(habits, habit.Id)
        {
            Name = habit.Name,
            Description = habit.Description,
            CategoryId = habit.CategoryId,
            StartDate = habit.StartDate
        };

        if (habit.Schedule is SelectedDaysSchedule selected)
        {
            model.IsDaily = false;
            model.Days.UnionWith(selected.Days);
        }

        return model;
    }

    /// <summary>Збирає вхідні дані для сервісу; може кинути ValidationException (наприклад, не вибрано жодного дня).</summary>
    public HabitInput BuildInput()
    {
        HabitSchedule schedule = IsDaily ? new DailySchedule() : new SelectedDaysSchedule(Days);
        return new HabitInput(Name, Description, CategoryId, schedule, StartDate);
    }

    /// <summary>Зберігає звичку через сервіс (створення або оновлення).</summary>
    public async Task SaveAsync()
    {
        HabitInput input = BuildInput();
        if (HabitId is { } id)
        {
            await _habits.UpdateAsync(id, input);
        }
        else
        {
            await _habits.CreateAsync(input);
        }
    }
}

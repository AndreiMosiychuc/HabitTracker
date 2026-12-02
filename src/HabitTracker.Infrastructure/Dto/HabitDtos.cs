namespace HabitTracker.Infrastructure.Dto;

/// <summary>Форма розкладу у файлі: <c>{ "type": "SelectedDays", "days": [1, 3, 5] }</c>.</summary>
public sealed class ScheduleDto
{
    /// <summary>Тип розкладу: <c>Daily</c> або <c>SelectedDays</c>.</summary>
    public string Type { get; set; } = string.Empty;

    /// <summary>Дні тижня (0 — неділя … 6 — субота) для типу <c>SelectedDays</c>.</summary>
    public List<int>? Days { get; set; }
}

/// <summary>Форма звички у файлі. Окремий від сутності клас тримає Domain вільним від знань про JSON.</summary>
public sealed class HabitDto
{
    /// <summary>Ідентифікатор.</summary>
    public Guid Id { get; set; }

    /// <summary>Назва.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Опис.</summary>
    public string? Description { get; set; }

    /// <summary>Ідентифікатор категорії.</summary>
    public Guid CategoryId { get; set; }

    /// <summary>Розклад.</summary>
    public ScheduleDto? Schedule { get; set; }

    /// <summary>Дата початку.</summary>
    public DateOnly StartDate { get; set; }

    /// <summary>Статус: <c>Active</c> або <c>Archived</c>.</summary>
    public string Status { get; set; } = "Active";

    /// <summary>Момент створення (UTC).</summary>
    public DateTime CreatedAtUtc { get; set; }
}

/// <summary>Форма категорії у файлі.</summary>
public sealed class CategoryDto
{
    /// <summary>Ідентифікатор.</summary>
    public Guid Id { get; set; }

    /// <summary>Назва.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Колір у форматі #RRGGBB.</summary>
    public string ColorHex { get; set; } = string.Empty;
}

/// <summary>Форма запису виконання у файлі.</summary>
public sealed class HabitRecordDto
{
    /// <summary>Ідентифікатор запису.</summary>
    public Guid Id { get; set; }

    /// <summary>Ідентифікатор звички.</summary>
    public Guid HabitId { get; set; }

    /// <summary>Дата виконання.</summary>
    public DateOnly Date { get; set; }

    /// <summary>Момент відмітки (UTC).</summary>
    public DateTime CompletedAtUtc { get; set; }
}

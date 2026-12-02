using System.Globalization;
using HabitTracker.Domain.Common;
using HabitTracker.Domain.Enums;
using HabitTracker.Domain.Exceptions;
using HabitTracker.Domain.Scheduling;

namespace HabitTracker.Domain.Entities;

/// <summary>
/// Звичка — головна сутність предметної області. Зберігає власні дані й знає правила щодо себе:
/// коли вона запланована, який статус має день і чи можна відмітити виконання.
/// Стан змінюється лише через методи, які не допускають некоректних значень.
/// </summary>
public sealed class Habit : IEntity
{
    /// <summary>Максимальна довжина назви звички.</summary>
    public const int MaxNameLength = 100;

    /// <summary>Максимальна довжина опису звички.</summary>
    public const int MaxDescriptionLength = 500;

    /// <summary>Створює нову активну звичку з новим ідентифікатором.</summary>
    /// <param name="name">Назва (1–100 символів після обрізання пробілів).</param>
    /// <param name="categoryId">Ідентифікатор категорії (обов'язковий).</param>
    /// <param name="schedule">Розклад виконання.</param>
    /// <param name="startDate">Дата початку формування звички.</param>
    /// <param name="description">Опис (до 500 символів, необов'язковий).</param>
    /// <exception cref="ValidationException">Хоча б одне значення некоректне.</exception>
    public Habit(string name, Guid categoryId, HabitSchedule schedule, DateOnly startDate, string? description = null)
        : this(Guid.NewGuid(), name, categoryId, schedule, startDate, description, HabitStatus.Active, DateTime.UtcNow)
    {
    }

    /// <summary>Відновлює звичку зі сховища з наявним станом; дані проходять ту саму валідацію.</summary>
    /// <param name="id">Ідентифікатор.</param>
    /// <param name="name">Назва.</param>
    /// <param name="categoryId">Ідентифікатор категорії.</param>
    /// <param name="schedule">Розклад виконання.</param>
    /// <param name="startDate">Дата початку.</param>
    /// <param name="description">Опис.</param>
    /// <param name="status">Статус (активна або заархівована).</param>
    /// <param name="createdAtUtc">Момент створення, час у UTC.</param>
    /// <exception cref="ValidationException">Хоча б одне значення некоректне.</exception>
    public Habit(
        Guid id,
        string name,
        Guid categoryId,
        HabitSchedule schedule,
        DateOnly startDate,
        string? description,
        HabitStatus status,
        DateTime createdAtUtc)
    {
        Id = Guard.RequireId(id, nameof(Id), "Ідентифікатор");
        Name = Guard.RequireText(name, nameof(Name), "Назва", MaxNameLength);
        Description = Guard.OptionalText(description, nameof(Description), "Опис", MaxDescriptionLength);
        CategoryId = Guard.RequireId(categoryId, nameof(CategoryId), "Категорія");
        Schedule = Guard.RequireNotNull(schedule, nameof(Schedule), "Розклад");
        StartDate = startDate;
        Status = Enum.IsDefined(status)
            ? status
            : throw new ValidationException(nameof(Status), "Недопустимий статус звички.");
        CreatedAtUtc = Guard.RequireUtc(createdAtUtc, nameof(CreatedAtUtc), "Дата створення");
    }

    /// <inheritdoc />
    public Guid Id { get; }

    /// <summary>Назва звички.</summary>
    public string Name { get; private set; }

    /// <summary>Опис звички; <c>null</c>, якщо не вказано.</summary>
    public string? Description { get; private set; }

    /// <summary>Ідентифікатор категорії.</summary>
    public Guid CategoryId { get; private set; }

    /// <summary>Розклад виконання.</summary>
    public HabitSchedule Schedule { get; private set; }

    /// <summary>Дата початку формування звички; раніше за неї звичка не вважається запланованою.</summary>
    public DateOnly StartDate { get; private set; }

    /// <summary>Статус: активна чи заархівована.</summary>
    public HabitStatus Status { get; private set; }

    /// <summary>Момент створення (UTC).</summary>
    public DateTime CreatedAtUtc { get; }

    /// <summary>
    /// Змінює всі редаговані поля одним викликом. Спершу перевіряються всі значення,
    /// і лише потім вони присвоюються, тож за помилки звичка лишається незмінною.
    /// </summary>
    /// <exception cref="ValidationException">Хоча б одне значення некоректне.</exception>
    public void UpdateDetails(string name, string? description, Guid categoryId, HabitSchedule schedule, DateOnly startDate)
    {
        string validName = Guard.RequireText(name, nameof(Name), "Назва", MaxNameLength);
        string? validDescription = Guard.OptionalText(description, nameof(Description), "Опис", MaxDescriptionLength);
        Guid validCategoryId = Guard.RequireId(categoryId, nameof(CategoryId), "Категорія");
        HabitSchedule validSchedule = Guard.RequireNotNull(schedule, nameof(Schedule), "Розклад");

        Name = validName;
        Description = validDescription;
        CategoryId = validCategoryId;
        Schedule = validSchedule;
        StartDate = startDate;
    }

    /// <summary>Архівує звичку.</summary>
    /// <exception cref="DomainException">Звичка вже заархівована.</exception>
    public void Archive()
    {
        if (Status == HabitStatus.Archived)
        {
            throw new DomainException("Звичку вже заархівовано.");
        }

        Status = HabitStatus.Archived;
    }

    /// <summary>Відновлює заархівовану звичку.</summary>
    /// <exception cref="DomainException">Звичка не заархівована.</exception>
    public void Restore()
    {
        if (Status == HabitStatus.Active)
        {
            throw new DomainException("Звичка вже активна.");
        }

        Status = HabitStatus.Active;
    }

    /// <summary>Чи запланована звичка на дату: не раніше дати початку й за розкладом.</summary>
    public bool IsScheduledOn(DateOnly date) => date >= StartDate && Schedule.IsScheduledOn(date);

    /// <summary>
    /// Визначає статус звички на дату. Єдине місце, де закладено, що таке
    /// «виконано», «пропущено» та «очікує»; ним користуються серії та статистика.
    /// </summary>
    /// <param name="date">Дата, для якої визначається статус.</param>
    /// <param name="isCompleted">Чи існує запис виконання за цю дату.</param>
    /// <param name="today">Поточна дата.</param>
    public DayStatus GetStatusOn(DateOnly date, bool isCompleted, DateOnly today)
    {
        if (!IsScheduledOn(date))
        {
            return DayStatus.NotScheduled;
        }

        if (isCompleted)
        {
            return DayStatus.Completed;
        }

        if (date > today)
        {
            return DayStatus.Upcoming;
        }

        return date == today ? DayStatus.Pending : DayStatus.Missed;
    }

    /// <summary>
    /// Створює запис виконання за дату після перевірки правил: звичка активна, дата не в майбутньому,
    /// не раніша за початок і запланована за розкладом. Унікальність запису перевіряє сервіс.
    /// </summary>
    /// <param name="date">Дата, за яку відмічається виконання.</param>
    /// <param name="today">Поточна дата.</param>
    /// <param name="nowUtc">Поточний момент у UTC.</param>
    /// <exception cref="DomainException">Звичка заархівована.</exception>
    /// <exception cref="ValidationException">Дата не відповідає правилам відмітки.</exception>
    public HabitRecord CreateRecord(DateOnly date, DateOnly today, DateTime nowUtc)
    {
        if (Status == HabitStatus.Archived)
        {
            throw new DomainException("Для заархівованої звички виконання відмічати не можна.");
        }

        if (date > today)
        {
            throw new ValidationException(
                nameof(date), $"Не можна відмітити виконання за майбутню дату ({Format(date)}).");
        }

        if (date < StartDate)
        {
            throw new ValidationException(
                nameof(date), $"Дата {Format(date)} раніша за дату початку звички ({Format(StartDate)}).");
        }

        if (!Schedule.IsScheduledOn(date))
        {
            throw new ValidationException(nameof(date), $"У цей день ({Format(date)}) звичку не заплановано.");
        }

        return new HabitRecord(Id, date, nowUtc);
    }

    private static string Format(DateOnly date) => date.ToString("dd.MM.yyyy", CultureInfo.InvariantCulture);
}

namespace HabitTracker.Domain.Enums;

/// <summary>Стан звички в життєвому циклі.</summary>
public enum HabitStatus
{
    /// <summary>Звичка активна: відображається у списках, враховується в статистиці.</summary>
    Active = 0,

    /// <summary>Звичка заархівована: історія зберігається, але звичка не входить до статистики.</summary>
    Archived = 1
}

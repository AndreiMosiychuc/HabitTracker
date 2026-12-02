using HabitTracker.Application.Abstractions;
using HabitTracker.Application.Services;

namespace HabitTracker.Presentation.Support;

/// <summary>
/// Набір сервісів, створених коренем композиції (Program.cs) і переданих формам.
/// Форми знають лише інтерфейси Application, а не конкретні класи сховищ.
/// </summary>
public sealed record AppServices(
    IHabitService Habits,
    ICategoryService Categories,
    ICompletionService Completion,
    IHabitQueryService Query,
    IStatisticsService Statistics,
    IBackupService Backup,
    TimeProvider Time,
    UiErrorHandler Errors);

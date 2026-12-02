using HabitTracker.Application.Models;
using HabitTracker.Domain.Common;

namespace HabitTracker.Application.Services;

/// <summary>Статистика та прогрес. Заархівовані звички виключаються з агрегованої статистики.</summary>
public interface IStatisticsService
{
    /// <summary>Підсумок за день.</summary>
    DaySummary GetDaySummary(DateOnly date);

    /// <summary>Статистика всіх активних звичок за період (кінець обрізається до сьогодні).</summary>
    PeriodStatistics GetPeriodStatistics(DateRange range);

    /// <summary>Статистика однієї звички за період (також для заархівованої).</summary>
    /// <exception cref="Domain.Exceptions.NotFoundException">Звичку не знайдено.</exception>
    PeriodStatistics GetHabitStatistics(Guid habitId, DateRange range);

    /// <summary>Серії однієї звички.</summary>
    /// <exception cref="Domain.Exceptions.NotFoundException">Звичку не знайдено.</exception>
    HabitStreak GetStreak(Guid habitId);

    /// <summary>Порівняння двох періодів.</summary>
    PeriodComparison Compare(DateRange current, DateRange previous);

    /// <summary>Дані головної панелі.</summary>
    DashboardSummary GetDashboard();
}

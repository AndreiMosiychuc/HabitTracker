namespace HabitTracker.Domain.Common;

/// <summary>Контракт сутності предметної області: має стабільний унікальний ідентифікатор.</summary>
public interface IEntity
{
    /// <summary>Унікальний ідентифікатор сутності.</summary>
    Guid Id { get; }
}

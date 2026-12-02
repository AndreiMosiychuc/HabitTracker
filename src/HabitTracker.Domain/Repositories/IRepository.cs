using HabitTracker.Domain.Common;

namespace HabitTracker.Domain.Repositories;

/// <summary>
/// Спільний контракт сховища сутностей. Оголошений у Domain, а реалізується в Infrastructure
/// (принцип інверсії залежностей): сервіси залежать від цього інтерфейсу, а не від JSON.
/// Читання виконується з пам'яті, змінювальні операції асинхронні, бо зберігають дані у файл.
/// </summary>
/// <typeparam name="T">Тип сутності.</typeparam>
public interface IRepository<T>
    where T : IEntity
{
    /// <summary>Завантажує дані зі сховища в пам'ять. Відсутній файл дає порожню колекцію.</summary>
    /// <exception cref="Exceptions.StorageException">Файл пошкоджений або недоступний.</exception>
    Task LoadAsync();

    /// <summary>Повертає всі об'єкти.</summary>
    IReadOnlyList<T> GetAll();

    /// <summary>Повертає об'єкт за ідентифікатором або <c>null</c>, якщо його немає.</summary>
    T? GetById(Guid id);

    /// <summary>Додає об'єкт і зберігає зміни.</summary>
    Task AddAsync(T item);

    /// <summary>Оновлює наявний об'єкт і зберігає зміни.</summary>
    Task UpdateAsync(T item);

    /// <summary>Видаляє об'єкт за ідентифікатором; повертає <c>false</c>, якщо його не було.</summary>
    Task<bool> RemoveAsync(Guid id);
}

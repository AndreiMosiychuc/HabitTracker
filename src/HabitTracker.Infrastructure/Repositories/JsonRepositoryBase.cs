using System.Text.Json;
using HabitTracker.Application.Abstractions;
using HabitTracker.Domain.Common;
using HabitTracker.Domain.Exceptions;
using HabitTracker.Domain.Repositories;
using HabitTracker.Infrastructure.Dto;
using HabitTracker.Infrastructure.Storage;

namespace HabitTracker.Infrastructure.Repositories;

/// <summary>
/// Спільна логіка JSON-репозиторію: колекція в пам'яті, автозбереження після кожної зміни,
/// атомарний запис, перевірка версії, відокремлення пошкоджених файлів і відкат пам'яті за збою запису.
/// Нащадки лише підключають мапери та власні індекси через віртуальні методи.
/// </summary>
/// <remarks>
/// Читання працюють з пам'яті без блокувань, змінювальні операції виконуються по черзі під <see cref="SemaphoreSlim"/>.
/// У Windows Forms усі виклики робляться з потоку інтерфейсу, тож гонок між читанням і записом немає.
/// </remarks>
/// <typeparam name="TEntity">Тип сутності.</typeparam>
/// <typeparam name="TDto">Тип елемента файлу.</typeparam>
public abstract class JsonRepositoryBase<TEntity, TDto> : IRepository<TEntity>
    where TEntity : IEntity
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true
    };

    private readonly JsonFileStore _store;
    private readonly string _filePath;
    private readonly IAppLogger _logger;
    private readonly bool _quarantineCorruptFiles;
    private readonly SemaphoreSlim _gate = new(1, 1);
    private readonly List<TEntity> _items = new();
    private readonly Dictionary<Guid, TEntity> _byId = new();

    /// <summary>Створює репозиторій.</summary>
    /// <param name="store">Файлове сховище.</param>
    /// <param name="filePath">Шлях до файлу даних.</param>
    /// <param name="logger">Журнал (необов'язковий).</param>
    /// <param name="quarantineCorruptFiles">Чи перейменовувати пошкоджений файл; для перевірки резервних копій вимикається.</param>
    protected JsonRepositoryBase(
        JsonFileStore store,
        string filePath,
        IAppLogger? logger = null,
        bool quarantineCorruptFiles = true)
    {
        _store = store ?? throw new ArgumentNullException(nameof(store));
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);
        _filePath = filePath;
        _logger = logger ?? NullAppLogger.Instance;
        _quarantineCorruptFiles = quarantineCorruptFiles;
    }

    /// <summary>Назва сутності для повідомлень про помилки (наприклад, «Звичку»).</summary>
    protected abstract string EntityDisplayName { get; }

    /// <summary>Поточні елементи в пам'яті (лише для читання нащадками).</summary>
    protected IReadOnlyList<TEntity> CurrentItems => _items;

    /// <summary>Перетворює сутність на DTO.</summary>
    protected abstract TDto ToDto(TEntity entity);

    /// <summary>Перетворює DTO на сутність (може кинути <see cref="DomainException"/> для некоректних даних).</summary>
    protected abstract TEntity ToEntity(TDto dto);

    /// <summary>Перевіряє унікальність перед додаванням або завантаженням; за порушення кидає виняток.</summary>
    protected virtual void ValidateUnique(TEntity item)
    {
    }

    /// <summary>Викликається після додавання елемента в пам'ять: нащадки оновлюють свої індекси.</summary>
    protected virtual void OnAdded(TEntity item)
    {
    }

    /// <summary>Викликається після видалення елемента з пам'яті.</summary>
    protected virtual void OnRemoved(TEntity item)
    {
    }

    /// <summary>Викликається, коли пам'ять очищається повністю.</summary>
    protected virtual void OnCleared()
    {
    }

    /// <inheritdoc />
    public async Task LoadAsync()
    {
        await _gate.WaitAsync();
        try
        {
            string? json = await _store.ReadAllTextAsync(_filePath);
            ResetState();
            if (json is null)
            {
                return;
            }

            List<TDto> dtos = ParseEnvelope(json);
            try
            {
                foreach (TDto? dto in dtos)
                {
                    if (dto is null)
                    {
                        throw new StorageException("Файл містить порожній елемент.", _filePath);
                    }

                    TEntity item = ToEntity(dto);
                    if (_byId.ContainsKey(item.Id))
                    {
                        throw new StorageException("Файл містить два елементи з однаковим ідентифікатором.", _filePath);
                    }

                    ValidateUnique(item);
                    RegisterInMemory(item);
                }
            }
            catch (StorageException ex)
            {
                ResetState();
                throw ContentError(ex.Message, ex);
            }
            catch (DomainException ex)
            {
                ResetState();
                throw ContentError(ex.Message, ex);
            }
        }
        finally
        {
            _gate.Release();
        }
    }

    /// <inheritdoc />
    public IReadOnlyList<TEntity> GetAll() => _items.ToArray();

    /// <inheritdoc />
    public TEntity? GetById(Guid id) => _byId.GetValueOrDefault(id);

    /// <inheritdoc />
    public async Task AddAsync(TEntity item)
    {
        ArgumentNullException.ThrowIfNull(item);
        await _gate.WaitAsync();
        try
        {
            if (_byId.ContainsKey(item.Id))
            {
                throw new DomainException($"{EntityDisplayName}: елемент з таким ідентифікатором уже існує.");
            }

            ValidateUnique(item);
            RegisterInMemory(item);
            try
            {
                await SaveAsync();
            }
            catch (StorageException)
            {
                UnregisterFromMemory(item);
                throw;
            }
        }
        finally
        {
            _gate.Release();
        }
    }

    /// <inheritdoc />
    public async Task UpdateAsync(TEntity item)
    {
        ArgumentNullException.ThrowIfNull(item);
        await _gate.WaitAsync();
        try
        {
            int index = _items.FindIndex(existing => existing.Id == item.Id);
            if (index < 0)
            {
                throw new NotFoundException(EntityDisplayName, item.Id);
            }

            TEntity previous = _items[index];
            OnRemoved(previous);
            _items[index] = item;
            _byId[item.Id] = item;
            OnAdded(item);

            try
            {
                await SaveAsync();
            }
            catch (StorageException)
            {
                OnRemoved(item);
                _items[index] = previous;
                _byId[item.Id] = previous;
                OnAdded(previous);
                throw;
            }
        }
        finally
        {
            _gate.Release();
        }
    }

    /// <inheritdoc />
    public async Task<bool> RemoveAsync(Guid id) => await RemoveWhereAsync(item => item.Id == id) > 0;

    /// <summary>Видаляє всі елементи, що відповідають умові, і зберігає файл; за збою запису відновлює пам'ять.</summary>
    /// <returns>Кількість видалених елементів.</returns>
    protected async Task<int> RemoveWhereAsync(Func<TEntity, bool> predicate)
    {
        await _gate.WaitAsync();
        try
        {
            List<TEntity> snapshot = _items.ToList();
            List<TEntity> removed = snapshot.Where(predicate).ToList();
            if (removed.Count == 0)
            {
                return 0;
            }

            foreach (TEntity item in removed)
            {
                UnregisterFromMemory(item);
            }

            try
            {
                await SaveAsync();
            }
            catch (StorageException)
            {
                ResetState();
                foreach (TEntity item in snapshot)
                {
                    RegisterInMemory(item);
                }

                throw;
            }

            return removed.Count;
        }
        finally
        {
            _gate.Release();
        }
    }

    private void RegisterInMemory(TEntity item)
    {
        _items.Add(item);
        _byId[item.Id] = item;
        OnAdded(item);
    }

    private void UnregisterFromMemory(TEntity item)
    {
        _items.Remove(item);
        _byId.Remove(item.Id);
        OnRemoved(item);
    }

    private void ResetState()
    {
        _items.Clear();
        _byId.Clear();
        OnCleared();
    }

    private async Task SaveAsync()
    {
        var envelope = new StorageEnvelope<TDto>
        {
            Version = StorageEnvelope<TDto>.CurrentVersion,
            Items = _items.Select(ToDto).ToList()
        };

        try
        {
            string json = JsonSerializer.Serialize(envelope, JsonOptions);
            await _store.WriteAtomicAsync(_filePath, json);
        }
        catch (StorageException ex)
        {
            _logger.Error($"Не вдалося зберегти «{Path.GetFileName(_filePath)}».", ex);
            throw;
        }
    }

    private List<TDto> ParseEnvelope(string json)
    {
        StorageEnvelope<TDto>? envelope;
        try
        {
            envelope = JsonSerializer.Deserialize<StorageEnvelope<TDto>>(json, JsonOptions);
        }
        catch (JsonException ex)
        {
            throw CorruptFile(ex);
        }

        if (envelope?.Items is null)
        {
            throw CorruptFile(null);
        }

        if (envelope.Version < 1 || envelope.Version > StorageEnvelope<TDto>.CurrentVersion)
        {
            throw ContentError(
                $"непідтримувана версія формату ({envelope.Version}); можливо, файл створено новішою версією застосунку.",
                null);
        }

        return envelope.Items;
    }

    /// <summary>
    /// Файл є коректним JSON, але його вміст неприйнятний (версія, правила предметної області, дублікати).
    /// Як і для синтаксично пошкодженого файлу, його перейменовують, щоб застосунок міг стартувати з порожніх даних.
    /// </summary>
    private StorageException ContentError(string reason, Exception? inner)
    {
        string? movedTo = _quarantineCorruptFiles ? _store.QuarantineCorruptFile(_filePath) : null;
        string message = $"Файл «{Path.GetFileName(_filePath)}» містить некоректні дані: {reason}"
            + (movedTo is null ? string.Empty : $" Його збережено як «{Path.GetFileName(movedTo)}».");
        _logger.Error(message, inner);
        return new StorageException(message, _filePath, inner);
    }

    private StorageException CorruptFile(Exception? inner)
    {
        string? movedTo = _quarantineCorruptFiles ? _store.QuarantineCorruptFile(_filePath) : null;
        string message = $"Файл «{Path.GetFileName(_filePath)}» пошкоджено."
            + (movedTo is null ? string.Empty : $" Його збережено як «{Path.GetFileName(movedTo)}», застосунок почне з порожніх даних.");
        _logger.Error(message, inner);
        return new StorageException(message, _filePath, inner);
    }
}

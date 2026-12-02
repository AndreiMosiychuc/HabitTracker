using System.Globalization;
using HabitTracker.Application.Abstractions;
using HabitTracker.Domain.Exceptions;
using HabitTracker.Domain.Repositories;
using HabitTracker.Infrastructure.Repositories;
using HabitTracker.Infrastructure.Storage;

namespace HabitTracker.Infrastructure.Backup;

/// <summary>
/// Резервні копії: кожна копія — окрема папка <c>backups\&lt;дата-час&gt;</c> із трьома файлами даних.
/// Відновлення спершу перевіряє копію окремими тимчасовими репозиторіями (не чіпаючи її файлів),
/// і лише потім замінює робочі файли; за збою посередині повертає попередній стан.
/// </summary>
public sealed class JsonBackupService : IBackupService
{
    private const string EmptyEnvelope = "{\n  \"version\": 1,\n  \"items\": []\n}";

    private readonly StoragePaths _paths;
    private readonly JsonFileStore _store;
    private readonly IHabitRepository _habits;
    private readonly ICategoryRepository _categories;
    private readonly IHabitRecordRepository _records;
    private readonly TimeProvider _time;
    private readonly IAppLogger _logger;

    /// <summary>Створює сервіс резервних копій.</summary>
    public JsonBackupService(
        StoragePaths paths,
        JsonFileStore store,
        IHabitRepository habits,
        ICategoryRepository categories,
        IHabitRecordRepository records,
        TimeProvider? timeProvider = null,
        IAppLogger? logger = null)
    {
        _paths = paths ?? throw new ArgumentNullException(nameof(paths));
        _store = store ?? throw new ArgumentNullException(nameof(store));
        _habits = habits ?? throw new ArgumentNullException(nameof(habits));
        _categories = categories ?? throw new ArgumentNullException(nameof(categories));
        _records = records ?? throw new ArgumentNullException(nameof(records));
        _time = timeProvider ?? TimeProvider.System;
        _logger = logger ?? NullAppLogger.Instance;
    }

    /// <inheritdoc />
    public async Task<string> CreateBackupAsync()
    {
        string stamp = _time.GetLocalNow().ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture);
        string target = Path.Combine(_paths.BackupsDirectory, stamp);
        int suffix = 1;
        while (Directory.Exists(target))
        {
            target = Path.Combine(_paths.BackupsDirectory, $"{stamp}-{suffix++}");
        }

        try
        {
            Directory.CreateDirectory(target);
            foreach (string source in _paths.DataFiles)
            {
                // Файл може ще не існувати (наприклад, жодної відмітки): тоді копія містить порожній файл.
                string content = await _store.ReadAllTextAsync(source) ?? EmptyEnvelope;
                await _store.WriteAtomicAsync(Path.Combine(target, Path.GetFileName(source)), content);
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            throw new StorageException("Не вдалося створити резервну копію.", target, ex);
        }

        _logger.Info($"Створено резервну копію: {target}");
        return target;
    }

    /// <inheritdoc />
    public async Task RestoreAsync(string backupPath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(backupPath);

        if (!Directory.Exists(backupPath))
        {
            throw new StorageException("Папку резервної копії не знайдено.", backupPath);
        }

        // 1. Копія має містити всі три файли.
        foreach (string file in _paths.DataFiles)
        {
            string name = Path.GetFileName(file);
            if (!File.Exists(Path.Combine(backupPath, name)))
            {
                throw new StorageException($"У резервній копії немає файлу «{name}».", backupPath);
            }
        }

        // 2. Перевіряємо копію окремими репозиторіями; пошкоджені файли копії не перейменовуються.
        await ValidateBackupAsync(backupPath);

        // 3. Запам'ятовуємо поточні файли, щоб за збою повернути їх.
        var originals = new Dictionary<string, string?>();
        foreach (string file in _paths.DataFiles)
        {
            originals[file] = await _store.ReadAllTextAsync(file);
        }

        try
        {
            foreach (string file in _paths.DataFiles)
            {
                string content = await _store.ReadAllTextAsync(Path.Combine(backupPath, Path.GetFileName(file)))
                    ?? EmptyEnvelope;
                await _store.WriteAtomicAsync(file, content);
            }
        }
        catch (StorageException)
        {
            await RollbackAsync(originals);
            throw;
        }

        // 4. Перезавантажуємо робочі репозиторії, щоб пам'ять збіглася з відновленими файлами.
        await _categories.LoadAsync();
        await _habits.LoadAsync();
        await _records.LoadAsync();
        _logger.Info($"Дані відновлено з резервної копії: {backupPath}");
    }

    /// <inheritdoc />
    public IReadOnlyList<string> GetBackups()
    {
        if (!Directory.Exists(_paths.BackupsDirectory))
        {
            return Array.Empty<string>();
        }

        return Directory.EnumerateDirectories(_paths.BackupsDirectory)
            .OrderByDescending(path => Path.GetFileName(path), StringComparer.Ordinal)
            .ToList();
    }

    private async Task ValidateBackupAsync(string backupPath)
    {
        var categories = new JsonCategoryRepository(
            _store, Path.Combine(backupPath, Path.GetFileName(_paths.CategoriesFile)), _logger, quarantineCorruptFiles: false);
        var habits = new JsonHabitRepository(
            _store, Path.Combine(backupPath, Path.GetFileName(_paths.HabitsFile)), _logger, quarantineCorruptFiles: false);
        var records = new JsonHabitRecordRepository(
            _store, Path.Combine(backupPath, Path.GetFileName(_paths.RecordsFile)), _logger, quarantineCorruptFiles: false);

        await categories.LoadAsync();
        await habits.LoadAsync();
        await records.LoadAsync();
    }

    private async Task RollbackAsync(Dictionary<string, string?> originals)
    {
        foreach ((string file, string? content) in originals)
        {
            try
            {
                if (content is null)
                {
                    File.Delete(file);
                }
                else
                {
                    await _store.WriteAtomicAsync(file, content);
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or StorageException)
            {
                _logger.Error($"Не вдалося повернути файл «{Path.GetFileName(file)}» після невдалого відновлення.", ex);
            }
        }
    }
}

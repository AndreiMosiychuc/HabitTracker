using HabitTracker.Domain.Exceptions;
using HabitTracker.Infrastructure.Repositories;
using HabitTracker.Infrastructure.Storage;

namespace HabitTracker.Tests.Infrastructure;

/// <summary>Сховище, яке за потреби імітує збій запису на диск.</summary>
internal sealed class FailingFileStore : JsonFileStore
{
    public bool FailWrites { get; set; }

    public override Task WriteAtomicAsync(string path, string content) =>
        FailWrites
            ? Task.FromException(new StorageException("Імітований збій запису", path))
            : base.WriteAtomicAsync(path, content);
}

/// <summary>Набір реальних JSON-репозиторіїв у тимчасовій папці.</summary>
internal sealed class StorageFixture : IDisposable
{
    private readonly Support.TempDirectory _temp = new();

    public StorageFixture()
    {
        Paths = new StoragePaths(_temp.FullPath);
        Directory.CreateDirectory(Paths.DataDirectory);
        Store = new FailingFileStore();
        Habits = new JsonHabitRepository(Store, Paths.HabitsFile);
        Categories = new JsonCategoryRepository(Store, Paths.CategoriesFile);
        Records = new JsonHabitRecordRepository(Store, Paths.RecordsFile);
    }

    public StoragePaths Paths { get; }

    public FailingFileStore Store { get; }

    public JsonHabitRepository Habits { get; }

    public JsonCategoryRepository Categories { get; }

    public JsonHabitRecordRepository Records { get; }

    /// <summary>Створює нові репозиторії над тими самими файлами — імітує перезапуск застосунку.</summary>
    public (JsonHabitRepository Habits, JsonCategoryRepository Categories, JsonHabitRecordRepository Records) Reopen() =>
        (new JsonHabitRepository(Store, Paths.HabitsFile),
         new JsonCategoryRepository(Store, Paths.CategoriesFile),
         new JsonHabitRecordRepository(Store, Paths.RecordsFile));

    public void Dispose() => _temp.Dispose();
}

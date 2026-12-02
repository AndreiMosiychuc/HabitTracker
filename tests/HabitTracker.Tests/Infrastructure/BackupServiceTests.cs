using HabitTracker.Domain.Entities;
using HabitTracker.Domain.Exceptions;
using HabitTracker.Domain.Scheduling;
using HabitTracker.Infrastructure.Backup;
using HabitTracker.Tests.Support;
using static HabitTracker.Tests.Support.TestData;

namespace HabitTracker.Tests.Infrastructure;

/// <summary>Тести резервного копіювання та відновлення.</summary>
public class BackupServiceTests : IDisposable
{
    private readonly StorageFixture _fx = new();
    private readonly JsonBackupService _backup;

    public BackupServiceTests()
    {
        _backup = new JsonBackupService(
            _fx.Paths, _fx.Store, _fx.Habits, _fx.Categories, _fx.Records, new TestTimeProvider(Nov(9)));
    }

    public void Dispose() => _fx.Dispose();

    private async Task<Habit> SeedOneHabitAsync(string name)
    {
        var category = new Category("Спорт");
        await _fx.Categories.AddAsync(category);
        var habit = new Habit(name, category.Id, new DailySchedule(), Nov(2));
        await _fx.Habits.AddAsync(habit);
        await _fx.Records.AddAsync(new HabitRecord(habit.Id, Nov(2), NowUtc()));
        return habit;
    }

    [Fact]
    public async Task CreateBackup_CopiesAllThreeFiles()
    {
        await SeedOneHabitAsync("Run");

        string path = await _backup.CreateBackupAsync();

        Assert.True(File.Exists(Path.Combine(path, "habits.json")));
        Assert.True(File.Exists(Path.Combine(path, "categories.json")));
        Assert.True(File.Exists(Path.Combine(path, "records.json")));
        Assert.Single(_backup.GetBackups());
    }

    [Fact]
    public async Task CreateBackup_WithNoData_ProducesLoadableEmptyFiles()
    {
        string path = await _backup.CreateBackupAsync();

        foreach (string name in new[] { "habits.json", "categories.json", "records.json" })
        {
            Assert.True(File.Exists(Path.Combine(path, name)));
        }
    }

    [Fact]
    public async Task Restore_ValidBackup_ReplacesCurrentData()
    {
        Habit original = await SeedOneHabitAsync("Run");
        string path = await _backup.CreateBackupAsync();

        await _fx.Habits.RemoveAsync(original.Id);
        await _fx.Habits.AddAsync(NewHabit(new DailySchedule(), Nov(3), "Other"));

        await _backup.RestoreAsync(path);

        Habit restored = Assert.Single(_fx.Habits.GetAll());
        Assert.Equal(original.Id, restored.Id);
        Assert.Single(_fx.Records.GetAll());
    }

    [Fact]
    public async Task Restore_CorruptedBackup_KeepsCurrentDataAndDoesNotRenameBackupFile()
    {
        Habit current = await SeedOneHabitAsync("Run");
        string path = await _backup.CreateBackupAsync();
        string backupHabits = Path.Combine(path, "habits.json");
        await File.WriteAllTextAsync(backupHabits, "{ broken");

        await Assert.ThrowsAsync<StorageException>(() => _backup.RestoreAsync(path));

        Assert.Equal(current.Id, Assert.Single(_fx.Habits.GetAll()).Id);
        Assert.True(File.Exists(backupHabits));
        Assert.Empty(Directory.GetFiles(path, "*.corrupt-*"));
    }

    [Fact]
    public async Task Restore_BackupMissingFile_Throws()
    {
        await SeedOneHabitAsync("Run");
        string path = await _backup.CreateBackupAsync();
        File.Delete(Path.Combine(path, "records.json"));

        await Assert.ThrowsAsync<StorageException>(() => _backup.RestoreAsync(path));
    }

    [Fact]
    public async Task Restore_UnknownFolder_Throws()
    {
        await Assert.ThrowsAsync<StorageException>(
            () => _backup.RestoreAsync(Path.Combine(_fx.Paths.BackupsDirectory, "nope")));
    }
}

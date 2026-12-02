using HabitTracker.Application.Services;
using HabitTracker.Domain.Entities;
using HabitTracker.Domain.Exceptions;
using HabitTracker.Domain.Scheduling;
using HabitTracker.Infrastructure.Backup;
using HabitTracker.Tests.Support;
using static HabitTracker.Tests.Support.TestData;

namespace HabitTracker.Tests.Infrastructure;

/// <summary>Тести відновлення після пошкоджених даних і наскрізні сценарії на реальних файлах.</summary>
public class RecoveryAndIntegrationTests : IDisposable
{
    private readonly StorageFixture _fx = new();

    public void Dispose() => _fx.Dispose();

    [Fact]
    public async Task Load_UnsupportedVersion_QuarantinesFile_ThenStartsEmpty()
    {
        await File.WriteAllTextAsync(_fx.Paths.CategoriesFile, "{\"version\":99,\"items\":[]}");

        await Assert.ThrowsAsync<StorageException>(() => _fx.Categories.LoadAsync());

        Assert.False(File.Exists(_fx.Paths.CategoriesFile));
        Assert.Single(Directory.GetFiles(_fx.Paths.DataDirectory, "categories.json.corrupt-*"));

        await _fx.Categories.LoadAsync();
        Assert.Empty(_fx.Categories.GetAll());
    }

    [Fact]
    public async Task Load_InvalidContent_QuarantinesFile_ThenStartsEmpty()
    {
        await _fx.Habits.AddAsync(NewHabit(new DailySchedule(), Nov(2), "Run"));
        string json = await File.ReadAllTextAsync(_fx.Paths.HabitsFile);
        await File.WriteAllTextAsync(_fx.Paths.HabitsFile, json.Replace("\"Run\"", "\"\""));

        var reopened = _fx.Reopen();
        await Assert.ThrowsAsync<StorageException>(() => reopened.Habits.LoadAsync());

        Assert.Single(Directory.GetFiles(_fx.Paths.DataDirectory, "habits.json.corrupt-*"));
        await reopened.Habits.LoadAsync();
        Assert.Empty(reopened.Habits.GetAll());
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("{\"version\":1,\"items\":null}")]
    [InlineData("null")]
    public async Task Load_StructurallyEmptyFile_IsTreatedAsCorrupted(string content)
    {
        await File.WriteAllTextAsync(_fx.Paths.RecordsFile, content);

        await Assert.ThrowsAsync<StorageException>(() => _fx.Records.LoadAsync());
        Assert.Single(Directory.GetFiles(_fx.Paths.DataDirectory, "records.json.corrupt-*"));
    }

    [Fact]
    public async Task Load_MissingItemsProperty_IsTreatedAsEmptyList()
    {
        await File.WriteAllTextAsync(_fx.Paths.HabitsFile, "{\"version\":1}");

        await _fx.Habits.LoadAsync();

        Assert.Empty(_fx.Habits.GetAll());
        Assert.Empty(Directory.GetFiles(_fx.Paths.DataDirectory, "*.corrupt-*"));
    }


    [Fact]
    public async Task Load_EmptyItemsList_IsValid()
    {
        await File.WriteAllTextAsync(_fx.Paths.HabitsFile, "{\"version\":1,\"items\":[]}");

        await _fx.Habits.LoadAsync();

        Assert.Empty(_fx.Habits.GetAll());
        Assert.Empty(Directory.GetFiles(_fx.Paths.DataDirectory, "*.corrupt-*"));
    }

    [Fact]
    public async Task Save_LeavesNoTemporaryFiles()
    {
        await _fx.Habits.AddAsync(NewHabit());

        string[] files = Directory.GetFiles(_fx.Paths.DataDirectory);

        Assert.Equal("habits.json", Path.GetFileName(Assert.Single(files)));
    }

    [Fact]
    public async Task ParallelAdds_AreAllPersisted()
    {
        Guid habitId = Guid.NewGuid();
        var tasks = Enumerable.Range(1, 25)
            .Select(day => _fx.Records.AddAsync(new HabitRecord(habitId, new DateOnly(2026, 11, 1).AddDays(day - 1), NowUtc())));

        await Task.WhenAll(tasks);

        var reopened = _fx.Reopen();
        await reopened.Records.LoadAsync();
        Assert.Equal(25, reopened.Records.GetByHabit(habitId).Count);
    }

    [Fact]
    public async Task FullCycle_CreateMarkRestart_PreservesDataAndStreak()
    {
        var time = new TestTimeProvider(Nov(8));
        var categoryService = new CategoryService(_fx.Categories, _fx.Habits);
        await categoryService.EnsureDefaultCategoriesAsync();
        Category category = _fx.Categories.GetAll().First();

        var habitService = new HabitService(_fx.Habits, _fx.Categories, _fx.Records, time);
        var completion = new CompletionService(_fx.Habits, _fx.Records, time);
        Habit habit = await habitService.CreateAsync(new HabitTracker.Application.Models.HabitInput(
            "Біг", "Вранці", category.Id, new DailySchedule(), Nov(2)));
        foreach (int day in new[] { 2, 3, 4 })
        {
            await completion.MarkCompletedAsync(habit.Id, Nov(day));
        }

        // «Перезапуск»: нові репозиторії над тими самими файлами.
        var reopened = _fx.Reopen();
        await reopened.Categories.LoadAsync();
        await reopened.Habits.LoadAsync();
        await reopened.Records.LoadAsync();

        var statistics = new StatisticsService(reopened.Habits, reopened.Records, new StreakCalculator(), time);
        var streak = statistics.GetStreak(habit.Id);

        Assert.Equal("Вранці", reopened.Habits.GetById(habit.Id)!.Description);
        Assert.Equal(3, reopened.Records.GetByHabit(habit.Id).Count);
        Assert.Equal(3, streak.Longest);
        Assert.Equal(0, streak.Current);
    }

    [Fact]
    public async Task FullCycle_DeleteHabit_RemovesRecordsFromDisk()
    {
        var time = new TestTimeProvider(Nov(8));
        var category = new Category("Спорт");
        await _fx.Categories.AddAsync(category);
        var habitService = new HabitService(_fx.Habits, _fx.Categories, _fx.Records, time);
        var completion = new CompletionService(_fx.Habits, _fx.Records, time);
        Habit habit = await habitService.CreateAsync(new HabitTracker.Application.Models.HabitInput(
            "Біг", null, category.Id, new DailySchedule(), Nov(2)));
        await completion.MarkCompletedAsync(habit.Id, Nov(3));

        await habitService.DeleteAsync(habit.Id);

        var reopened = _fx.Reopen();
        await reopened.Habits.LoadAsync();
        await reopened.Records.LoadAsync();
        Assert.Empty(reopened.Habits.GetAll());
        Assert.Empty(reopened.Records.GetAll());
    }

    [Fact]
    public async Task Restore_BackupWithUnsupportedVersion_IsRejectedAndNotRenamed()
    {
        var backup = new JsonBackupService(
            _fx.Paths, _fx.Store, _fx.Habits, _fx.Categories, _fx.Records, new TestTimeProvider(Nov(9)));
        string path = await backup.CreateBackupAsync();
        string file = Path.Combine(path, "categories.json");
        await File.WriteAllTextAsync(file, "{\"version\":99,\"items\":[]}");

        await Assert.ThrowsAsync<StorageException>(() => backup.RestoreAsync(path));

        Assert.True(File.Exists(file));
        Assert.Empty(Directory.GetFiles(path, "*.corrupt-*"));
    }
}

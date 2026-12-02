using HabitTracker.Domain.Entities;
using HabitTracker.Domain.Enums;
using HabitTracker.Domain.Exceptions;
using HabitTracker.Domain.Scheduling;
using HabitTracker.Infrastructure.Repositories;
using static HabitTracker.Tests.Support.TestData;

namespace HabitTracker.Tests.Infrastructure;

/// <summary>Тести JSON-сховища.</summary>
public class JsonRepositoryTests : IDisposable
{
    private readonly StorageFixture _fx = new();

    public void Dispose() => _fx.Dispose();

    [Fact]
    public async Task Load_MissingFiles_GivesEmptyRepositories()
    {
        await _fx.Habits.LoadAsync();
        await _fx.Categories.LoadAsync();
        await _fx.Records.LoadAsync();

        Assert.Empty(_fx.Habits.GetAll());
        Assert.Empty(_fx.Categories.GetAll());
        Assert.Empty(_fx.Records.GetAll());
    }

    [Fact]
    public async Task Habit_RoundTrip_PreservesAllFields()
    {
        var category = new Category("Спорт");
        await _fx.Categories.AddAsync(category);
        var habit = new Habit(Guid.NewGuid(), "Зарядка", category.Id, MonWedFri(), Nov(2), "Щоранку",
            HabitStatus.Archived, new DateTime(2026, 11, 1, 7, 30, 0, DateTimeKind.Utc));
        await _fx.Habits.AddAsync(habit);

        var reopened = _fx.Reopen();
        await reopened.Habits.LoadAsync();
        Habit loaded = Assert.Single(reopened.Habits.GetAll());

        Assert.Equal(habit.Id, loaded.Id);
        Assert.Equal("Зарядка", loaded.Name);
        Assert.Equal("Щоранку", loaded.Description);
        Assert.Equal(category.Id, loaded.CategoryId);
        Assert.Equal(habit.Schedule, loaded.Schedule);
        Assert.Equal(Nov(2), loaded.StartDate);
        Assert.Equal(HabitStatus.Archived, loaded.Status);
        Assert.Equal(habit.CreatedAtUtc, loaded.CreatedAtUtc);
    }

    [Fact]
    public async Task DailySchedule_RoundTrip()
    {
        Habit habit = NewHabit(new DailySchedule(), Nov(2));
        await _fx.Habits.AddAsync(habit);

        var reopened = _fx.Reopen();
        await reopened.Habits.LoadAsync();

        Assert.IsType<DailySchedule>(Assert.Single(reopened.Habits.GetAll()).Schedule);
    }

    [Fact]
    public async Task Category_RoundTrip_AndFindByNameIgnoresCase()
    {
        await _fx.Categories.AddAsync(new Category("Навчання", "#112233"));

        var reopened = _fx.Reopen();
        await reopened.Categories.LoadAsync();

        Category? found = reopened.Categories.FindByName("НАВЧАННЯ");
        Assert.NotNull(found);
        Assert.Equal("#112233", found.ColorHex, ignoreCase: true);
    }

    [Fact]
    public async Task Load_TruncatedJson_ThrowsStorageException_AndQuarantinesFile()
    {
        await File.WriteAllTextAsync(_fx.Paths.HabitsFile, "{ \"version\": 1, \"items\": [ {");

        await Assert.ThrowsAsync<StorageException>(() => _fx.Habits.LoadAsync());

        Assert.False(File.Exists(_fx.Paths.HabitsFile));
        Assert.Single(Directory.GetFiles(_fx.Paths.DataDirectory, "habits.json.corrupt-*"));
        Assert.Empty(_fx.Habits.GetAll());
    }

    [Fact]
    public async Task Load_UnsupportedVersion_ThrowsStorageException()
    {
        await File.WriteAllTextAsync(_fx.Paths.CategoriesFile, "{\"version\":99,\"items\":[]}");
        await Assert.ThrowsAsync<StorageException>(() => _fx.Categories.LoadAsync());
    }

    [Fact]
    public async Task Load_UnknownScheduleType_ThrowsStorageException()
    {
        await _fx.Habits.AddAsync(NewHabit(new DailySchedule(), Nov(2)));
        string json = await File.ReadAllTextAsync(_fx.Paths.HabitsFile);
        Assert.Contains("\"Daily\"", json);
        await File.WriteAllTextAsync(_fx.Paths.HabitsFile, json.Replace("\"Daily\"", "\"Weird\""));

        var reopened = _fx.Reopen();
        await Assert.ThrowsAsync<StorageException>(() => reopened.Habits.LoadAsync());
    }

    [Fact]
    public async Task Load_EmptyHabitName_ThrowsStorageException()
    {
        await _fx.Habits.AddAsync(NewHabit(new DailySchedule(), Nov(2), "Run"));
        string json = await File.ReadAllTextAsync(_fx.Paths.HabitsFile);
        Assert.Contains("\"Run\"", json);
        await File.WriteAllTextAsync(_fx.Paths.HabitsFile, json.Replace("\"Run\"", "\"\""));

        var reopened = _fx.Reopen();
        await Assert.ThrowsAsync<StorageException>(() => reopened.Habits.LoadAsync());
    }

    [Fact]
    public async Task Load_DuplicateHabitAndDate_ThrowsStorageException()
    {
        Guid habitId = Guid.NewGuid();
        string Item() => $"{{\"id\":\"{Guid.NewGuid()}\",\"habitId\":\"{habitId}\",\"date\":\"2026-11-02\",\"completedAtUtc\":\"2026-11-02T08:00:00Z\"}}";
        await File.WriteAllTextAsync(_fx.Paths.RecordsFile, $"{{\"version\":1,\"items\":[{Item()},{Item()}]}}");

        await Assert.ThrowsAsync<StorageException>(() => _fx.Records.LoadAsync());
    }

    [Fact]
    public async Task Add_WhenWriteFails_RollsBackMemoryAndThrows()
    {
        await _fx.Habits.LoadAsync();
        _fx.Store.FailWrites = true;

        await Assert.ThrowsAsync<StorageException>(() => _fx.Habits.AddAsync(NewHabit()));

        Assert.Empty(_fx.Habits.GetAll());
    }

    [Fact]
    public async Task Records_AddExistsRemove()
    {
        Guid habitId = Guid.NewGuid();
        await _fx.Records.AddAsync(new HabitRecord(habitId, Nov(2), NowUtc()));
        await _fx.Records.AddAsync(new HabitRecord(habitId, Nov(4), NowUtc()));
        await _fx.Records.AddAsync(new HabitRecord(Guid.NewGuid(), Nov(2), NowUtc()));

        Assert.True(_fx.Records.Exists(habitId, Nov(2)));
        Assert.False(_fx.Records.Exists(habitId, Nov(3)));
        Assert.Equal(2, _fx.Records.GetByHabit(habitId).Count);
        Assert.Equal(2, _fx.Records.GetByDate(Nov(2)).Count);

        Assert.True(await _fx.Records.RemoveAsync(habitId, Nov(2)));
        Assert.False(_fx.Records.Exists(habitId, Nov(2)));
        Assert.Equal(1, await _fx.Records.RemoveByHabitAsync(habitId));
        Assert.Single(_fx.Records.GetAll());
    }

    [Fact]
    public async Task Records_DuplicatePair_ThrowsDuplicateRecordException()
    {
        Guid habitId = Guid.NewGuid();
        await _fx.Records.AddAsync(new HabitRecord(habitId, Nov(2), NowUtc()));

        await Assert.ThrowsAsync<DuplicateRecordException>(
            () => _fx.Records.AddAsync(new HabitRecord(habitId, Nov(2), NowUtc())));
    }

    [Fact]
    public async Task Update_PersistsChange()
    {
        Habit habit = NewHabit(new DailySchedule(), Nov(2), "Старе");
        await _fx.Habits.AddAsync(habit);
        habit.Archive();
        await _fx.Habits.UpdateAsync(habit);

        var reopened = _fx.Reopen();
        await reopened.Habits.LoadAsync();

        Assert.Equal(HabitStatus.Archived, Assert.Single(reopened.Habits.GetAll()).Status);
    }
}

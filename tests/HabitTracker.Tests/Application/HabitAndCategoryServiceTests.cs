using HabitTracker.Application.Models;
using HabitTracker.Domain.Entities;
using HabitTracker.Domain.Enums;
using HabitTracker.Domain.Exceptions;
using HabitTracker.Domain.Scheduling;
using HabitTracker.Tests.Support;
using static HabitTracker.Tests.Support.TestData;

namespace HabitTracker.Tests.Application;

/// <summary>Тести HabitService і CategoryService.</summary>
public class HabitAndCategoryServiceTests
{
    private readonly World _world = new(Nov(9));

    private HabitInput Input(string name = "Біг", Guid? categoryId = null, DateOnly? start = null) =>
        new(name, null, categoryId ?? _world.Sport.Id, new DailySchedule(), start ?? Nov(9));

    [Fact]
    public async Task Create_ValidInput_StoresActiveHabitAndRaisesEvent()
    {
        var service = _world.CreateHabitService();
        Habit? created = null;
        service.HabitCreated += (_, args) => created = args.Habit;

        Habit habit = await service.CreateAsync(Input());

        Assert.Same(habit, created);
        Assert.Single(service.GetAll());
        Assert.Equal("Біг", habit.Name);
    }

    [Fact]
    public async Task Create_EmptyName_ThrowsValidation_AndStoresNothing()
    {
        var service = _world.CreateHabitService();

        await Assert.ThrowsAsync<ValidationException>(() => service.CreateAsync(Input(name: "   ")));
        Assert.Empty(service.GetAll());
    }

    [Fact]
    public async Task Create_UnknownCategory_ThrowsNotFound()
    {
        var service = _world.CreateHabitService();
        await Assert.ThrowsAsync<NotFoundException>(() => service.CreateAsync(Input(categoryId: Guid.NewGuid())));
    }

    [Fact]
    public async Task Create_EmptyCategory_ThrowsValidation()
    {
        var service = _world.CreateHabitService();
        await Assert.ThrowsAsync<ValidationException>(() => service.CreateAsync(Input(categoryId: Guid.Empty)));
    }

    [Fact]
    public async Task Update_StartAfterFirstRecord_IsRejected()
    {
        Habit habit = _world.AddHabit("Біг", new DailySchedule(), Nov(2));
        _world.CompleteNov(habit, 3);
        var service = _world.CreateHabitService();

        await Assert.ThrowsAsync<ValidationException>(() => service.UpdateAsync(habit.Id, Input(start: Nov(5))));
    }

    [Fact]
    public async Task Update_ValidChange_AppliesAndRaisesEvent()
    {
        Habit habit = _world.AddHabit("Біг", new DailySchedule(), Nov(2));
        var service = _world.CreateHabitService();
        int updated = 0;
        service.HabitUpdated += (_, _) => updated++;

        await service.UpdateAsync(habit.Id, Input(name: "Пробіжка", start: Nov(2)));

        Assert.Equal("Пробіжка", service.GetById(habit.Id)!.Name);
        Assert.Equal(1, updated);
    }

    [Fact]
    public async Task ArchiveAndRestore_ChangeStatus()
    {
        Habit habit = _world.AddHabit("Біг", new DailySchedule(), Nov(2));
        var service = _world.CreateHabitService();

        await service.ArchiveAsync(habit.Id);
        Assert.Equal(HabitStatus.Archived, habit.Status);

        await service.RestoreAsync(habit.Id);
        Assert.Equal(HabitStatus.Active, habit.Status);
    }

    [Fact]
    public async Task Delete_RemovesHabitAndItsRecords()
    {
        Habit habit = _world.AddHabit("Біг", new DailySchedule(), Nov(2));
        Habit other = _world.AddHabit("Читання", new DailySchedule(), Nov(2));
        _world.CompleteNov(habit, 2, 3);
        _world.CompleteNov(other, 2);
        var service = _world.CreateHabitService();

        await service.DeleteAsync(habit.Id);

        Assert.Null(service.GetById(habit.Id));
        Assert.Empty(_world.RecordRepo.GetByHabit(habit.Id));
        Assert.Single(_world.RecordRepo.GetByHabit(other.Id));
    }

    [Fact]
    public async Task Delete_Unknown_ThrowsNotFound()
    {
        await Assert.ThrowsAsync<NotFoundException>(() => _world.CreateHabitService().DeleteAsync(Guid.NewGuid()));
    }

    [Fact]
    public async Task Archive_StorageFailure_PropagatesStorageException()
    {
        Habit habit = _world.AddHabit("Біг", new DailySchedule(), Nov(2));
        _world.HabitRepo.FailWith = new StorageException("Диск недоступний", "habits.json", null);

        await Assert.ThrowsAsync<StorageException>(() => _world.CreateHabitService().ArchiveAsync(habit.Id));
    }

    [Fact]
    public async Task Category_DuplicateName_IsRejectedIgnoringCase()
    {
        var service = _world.CreateCategoryService();
        await Assert.ThrowsAsync<ValidationException>(() => service.CreateAsync("спорт"));
    }

    [Fact]
    public async Task Category_Create_RaisesChangedEvent()
    {
        var service = _world.CreateCategoryService();
        int changed = 0;
        service.CategoriesChanged += (_, _) => changed++;

        await service.CreateAsync("Фінанси");

        Assert.Equal(1, changed);
        Assert.Equal(2, service.GetAll().Count);
    }

    [Fact]
    public async Task Category_DeleteInUse_IsRejected()
    {
        _world.AddHabit("Біг", new DailySchedule(), Nov(2));
        var service = _world.CreateCategoryService();

        await Assert.ThrowsAsync<CategoryInUseException>(() => service.DeleteAsync(_world.Sport.Id));
    }

    [Fact]
    public async Task Category_DeleteUnused_Succeeds()
    {
        Category unused = _world.AddCategory("Порожня");
        var service = _world.CreateCategoryService();

        await service.DeleteAsync(unused.Id);

        Assert.DoesNotContain(service.GetAll(), category => category.Id == unused.Id);
    }

    [Fact]
    public async Task Category_Rename_ToExistingName_IsRejected()
    {
        Category other = _world.AddCategory("Навчання");
        var service = _world.CreateCategoryService();

        await Assert.ThrowsAsync<ValidationException>(() => service.UpdateAsync(other.Id, "Спорт", Category.DefaultColor));
    }

    [Fact]
    public async Task EnsureDefaultCategories_OnlyWhenEmpty()
    {
        var empty = new World(Nov(9));
        await empty.CategoryRepo.RemoveAsync(empty.Sport.Id);
        var service = empty.CreateCategoryService();

        await service.EnsureDefaultCategoriesAsync();
        int count = service.GetAll().Count;
        Assert.True(count > 0);

        await service.EnsureDefaultCategoriesAsync();
        Assert.Equal(count, service.GetAll().Count);
    }
}

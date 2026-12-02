using HabitTracker.Domain.Entities;
using HabitTracker.Domain.Enums;
using HabitTracker.Domain.Exceptions;
using HabitTracker.Domain.Scheduling;
using HabitTracker.Presentation.ViewModels;
using HabitTracker.Tests.Support;
using static HabitTracker.Tests.Support.TestData;

namespace HabitTracker.Tests.Presentation;

/// <summary>Тести DashboardViewModel і HabitEditViewModel (VM-*).</summary>
public class DashboardAndEditViewModelTests
{
    private readonly World _world = new(Nov(8));

    private DashboardViewModel CreateDashboard() =>
        new(_world.CreateStatisticsService(), _world.CreateCompletionService(), _world.CreateCategoryService(), _world.Time);

    [Fact]
    public void Dashboard_StartsOnToday_AndShowsOnlyScheduledHabits()
    {
        _world.AddHabit("Щоденна", new DailySchedule(), Nov(2));
        _world.AddHabit("ПнСрПт", MonWedFri(), Nov(2));
        DashboardViewModel vm = CreateDashboard();

        vm.Refresh();

        Assert.True(vm.IsToday);
        DayRow row = Assert.Single(vm.Rows);
        Assert.Equal("Щоденна", row.Name);
        Assert.Equal(DayStatus.Pending, row.Status);
        Assert.Equal("Спорт", row.CategoryName);
    }

    [Fact]
    public async Task Toggle_MarksAndThenUnmarks()
    {
        Habit habit = _world.AddHabit("Щоденна", new DailySchedule(), Nov(2));
        DashboardViewModel vm = CreateDashboard();
        vm.Refresh();

        await vm.ToggleAsync(habit.Id);
        Assert.Equal(DayStatus.Completed, vm.Rows.Single().Status);
        Assert.Equal(100.0, vm.Summary.ProgressPercent);

        await vm.ToggleAsync(habit.Id);
        Assert.Equal(DayStatus.Pending, vm.Rows.Single().Status);
    }

    [Fact]
    public void GoNext_CannotPassToday_GoPreviousMovesBack()
    {
        DashboardViewModel vm = CreateDashboard();

        vm.GoNext();
        Assert.Equal(Nov(8), vm.Date);

        vm.GoPrevious();
        Assert.Equal(Nov(7), vm.Date);
        Assert.False(vm.IsToday);

        vm.GoToday();
        Assert.True(vm.IsToday);
    }

    [Fact]
    public async Task Toggle_OnPreviousDay_MarksMissedDay()
    {
        Habit habit = _world.AddHabit("Щоденна", new DailySchedule(), Nov(2));
        DashboardViewModel vm = CreateDashboard();
        vm.GoPrevious();
        vm.Refresh();
        Assert.Equal(DayStatus.Missed, vm.Rows.Single().Status);

        await vm.ToggleAsync(habit.Id);

        Assert.Equal(DayStatus.Completed, vm.Rows.Single().Status);
    }

    [Fact]
    public void Edit_ForNew_DailyBuildsDailySchedule()
    {
        var vm = HabitEditViewModel.ForNew(_world.CreateHabitService(), Nov(8), _world.Sport.Id);
        vm.Name = "Біг";

        var input = vm.BuildInput();

        Assert.IsType<DailySchedule>(input.Schedule);
        Assert.Equal(Nov(8), input.StartDate);
        Assert.True(vm.IsNew);
    }

    [Fact]
    public void Edit_SelectedDaysWithoutAnyDay_ThrowsValidation()
    {
        var vm = HabitEditViewModel.ForNew(_world.CreateHabitService(), Nov(8), _world.Sport.Id);
        vm.IsDaily = false;

        Assert.Throws<ValidationException>(() => vm.BuildInput());
    }

    [Fact]
    public void Edit_ForExisting_CopiesScheduleDays()
    {
        Habit habit = _world.AddHabit("Зарядка", MonWedFri(), Nov(2));

        var vm = HabitEditViewModel.ForExisting(_world.CreateHabitService(), habit);

        Assert.False(vm.IsNew);
        Assert.False(vm.IsDaily);
        Assert.Equal(3, vm.Days.Count);
        Assert.Contains(DayOfWeek.Wednesday, vm.Days);
    }

    [Fact]
    public async Task Edit_SaveNew_CreatesHabit()
    {
        var vm = HabitEditViewModel.ForNew(_world.CreateHabitService(), Nov(8), _world.Sport.Id);
        vm.Name = "Біг";

        await vm.SaveAsync();

        Assert.Equal("Біг", Assert.Single(_world.HabitRepo.GetAll()).Name);
    }

    [Fact]
    public async Task Edit_SaveWithEmptyName_ThrowsValidationForNameField()
    {
        var vm = HabitEditViewModel.ForNew(_world.CreateHabitService(), Nov(8), _world.Sport.Id);
        vm.Name = "  ";

        var ex = await Assert.ThrowsAsync<ValidationException>(() => vm.SaveAsync());

        Assert.Equal("Name", ex.PropertyName);
        Assert.Empty(_world.HabitRepo.GetAll());
    }

    [Fact]
    public async Task Edit_SaveExisting_UpdatesHabit()
    {
        Habit habit = _world.AddHabit("Стара назва", new DailySchedule(), Nov(2));
        var vm = HabitEditViewModel.ForExisting(_world.CreateHabitService(), habit);
        vm.Name = "Нова назва";

        await vm.SaveAsync();

        Assert.Equal("Нова назва", _world.HabitRepo.GetById(habit.Id)!.Name);
    }
}

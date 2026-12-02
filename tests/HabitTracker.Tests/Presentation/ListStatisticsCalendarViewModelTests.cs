using HabitTracker.Application.Abstractions;
using HabitTracker.Domain.Entities;
using HabitTracker.Domain.Enums;
using HabitTracker.Domain.Exceptions;
using HabitTracker.Domain.Scheduling;
using HabitTracker.Presentation.ViewModels;
using HabitTracker.Tests.Support;
using static HabitTracker.Tests.Support.TestData;

namespace HabitTracker.Tests.Presentation;

/// <summary>Тести решти ViewModel та форматування (VM-*)..</summary>
public class ListStatisticsCalendarViewModelTests
{
    private readonly World _world = new(Nov(8));
    private readonly Habit _a;
    private readonly Habit _b;

    public ListStatisticsCalendarViewModelTests()
    {
        _a = _world.AddHabit("A", new DailySchedule(), Nov(2));
        _b = _world.AddHabit("B", MonWedFri(), Nov(2));
        _world.CompleteNov(_a, 2, 3, 4, 6, 7);
        _world.CompleteNov(_b, 2, 4);
    }

    [Fact]
    public void Formatting_Percent()
    {
        Assert.Equal("—", Formatting.Percent(null));
        Assert.Equal("0%", Formatting.Percent(0));
        Assert.Equal("83%", Formatting.Percent(83.33));
        Assert.Equal("13%", Formatting.Percent(12.5));
    }

    [Fact]
    public void Formatting_Streak()
    {
        Assert.Equal("—", Formatting.Streak(0));
        Assert.Equal("5 дн.", Formatting.Streak(5));
    }

    [Fact]
    public void List_DefaultFilterShowsOnlyActive()
    {
        _world.AddHabit("Архівна", new DailySchedule(), Nov(2), HabitStatus.Archived);
        var vm = new HabitListViewModel(_world.CreateQueryService(), _world.CreateHabitService(), _world.CreateCategoryService());

        vm.Refresh();

        Assert.Equal(new[] { "A", "B" }, vm.Items.Select(o => o.Habit.Name));
    }

    [Fact]
    public async Task List_ArchiveMovesHabitOutOfActiveList()
    {
        var vm = new HabitListViewModel(_world.CreateQueryService(), _world.CreateHabitService(), _world.CreateCategoryService());
        vm.Refresh();

        await vm.ArchiveAsync(_a.Id);

        Assert.Equal(new[] { "B" }, vm.Items.Select(o => o.Habit.Name));
    }

    [Fact]
    public async Task List_DeleteRemovesHabit()
    {
        var vm = new HabitListViewModel(_world.CreateQueryService(), _world.CreateHabitService(), _world.CreateCategoryService());

        await vm.DeleteAsync(_b.Id);

        Assert.Equal(new[] { "A" }, vm.Items.Select(o => o.Habit.Name));
    }

    [Fact]
    public void List_SearchTextFiltersByName()
    {
        var vm = new HabitListViewModel(_world.CreateQueryService(), _world.CreateHabitService(), _world.CreateCategoryService())
        {
            SearchText = "b"
        };

        vm.Refresh();

        Assert.Equal("B", Assert.Single(vm.Items).Habit.Name);
    }

    [Fact]
    public void Statistics_WeekRanges()
    {
        var vm = new StatisticsViewModel(_world.CreateStatisticsService(), _world.CreateHabitService(), _world.Time);

        vm.Refresh();

        Assert.Equal(Nov(2), vm.CurrentRange.Start);
        Assert.Equal(Nov(8), vm.CurrentRange.End);
        Assert.Equal(new DateOnly(2026, 10, 26), vm.PreviousRange.Start);
        Assert.Equal(Nov(1), vm.PreviousRange.End);
    }

    [Fact]
    public void Statistics_MonthRanges()
    {
        var vm = new StatisticsViewModel(_world.CreateStatisticsService(), _world.CreateHabitService(), _world.Time)
        {
            Period = StatisticsPeriod.Month
        };

        vm.Refresh();

        Assert.Equal(Nov(1), vm.CurrentRange.Start);
        Assert.Equal(Nov(30), vm.CurrentRange.End);
        Assert.Equal(new DateOnly(2026, 10, 1), vm.PreviousRange.Start);
        Assert.Equal(new DateOnly(2026, 10, 31), vm.PreviousRange.End);
    }

    [Fact]
    public void Statistics_RowsAndComparison()
    {
        var vm = new StatisticsViewModel(_world.CreateStatisticsService(), _world.CreateHabitService(), _world.Time);

        vm.Refresh();

        Assert.Equal(2, vm.Rows.Count);
        HabitStatRow a = vm.Rows.Single(row => row.Name == "A");
        Assert.Equal(5, a.Completed);
        Assert.Equal(1, a.Missed);
        Assert.Equal(3, a.LongestStreak);
        Assert.Equal(7, vm.Comparison!.Current.Completed);
        Assert.Equal("Немає даних для порівняння", vm.DeltaText);
    }

    [Fact]
    public void Calendar_BuildsMonthWithDayTotals()
    {
        var vm = new CalendarViewModel(_world.CreateStatisticsService(), _world.Time);

        vm.Refresh();

        Assert.Equal(30, vm.Days.Count);
        CalendarDay sixth = vm.Days[5];
        Assert.Equal(Nov(6), sixth.Date);
        Assert.Equal(1, sixth.Completed);
        Assert.Equal(2, sixth.Planned);
        Assert.Equal(0.5, sixth.Ratio);
        Assert.Null(vm.Days[0].Ratio);
        Assert.Equal(Nov(8), vm.SelectedDate);
        Assert.Contains("2026", vm.Title);
    }

    [Fact]
    public void Calendar_PreviousMonthHas31Days()
    {
        var vm = new CalendarViewModel(_world.CreateStatisticsService(), _world.Time);

        vm.GoPreviousMonth();
        vm.Refresh();

        Assert.Equal(31, vm.Days.Count);
        Assert.Equal(new DateOnly(2026, 10, 1), vm.Month);
    }

    [Fact]
    public async Task Categories_RowsCountHabits_AndDeleteInUseIsRejected()
    {
        var vm = new CategoriesViewModel(_world.CreateCategoryService(), _world.CreateHabitService());
        vm.Refresh();

        Assert.Equal(2, vm.Rows.Single(row => row.Name == "Спорт").HabitCount);
        await Assert.ThrowsAsync<CategoryInUseException>(() => vm.DeleteAsync(_world.Sport.Id));
    }

    [Fact]
    public async Task Categories_CreateAddsRow()
    {
        var vm = new CategoriesViewModel(_world.CreateCategoryService(), _world.CreateHabitService());

        await vm.CreateAsync("Фінанси", "#112233");

        Assert.Contains(vm.Rows, row => row.Name == "Фінанси" && row.HabitCount == 0);
    }

    [Fact]
    public async Task Backup_ListShowsFolderNames_AndCreateRefreshes()
    {
        var fake = new FakeBackupService();
        var vm = new BackupViewModel(fake);

        await vm.CreateAsync();

        BackupItem item = Assert.Single(vm.Items);
        Assert.Equal("20261108-120000", item.Title);
    }

    private sealed class FakeBackupService : IBackupService
    {
        private readonly List<string> _paths = new();

        public Task<string> CreateBackupAsync()
        {
            string path = Path.Combine("backups", "20261108-120000");
            _paths.Add(path);
            return Task.FromResult(path);
        }

        public Task RestoreAsync(string backupPath) => Task.CompletedTask;

        public IReadOnlyList<string> GetBackups() => _paths;
    }
}

using HabitTracker.Application.Events;
using HabitTracker.Domain.Entities;
using HabitTracker.Domain.Enums;
using HabitTracker.Domain.Exceptions;
using HabitTracker.Domain.Scheduling;
using HabitTracker.Tests.Support;
using static HabitTracker.Tests.Support.TestData;

namespace HabitTracker.Tests.Application;

/// <summary>Тести відмітки виконання</summary>
public class CompletionServiceTests
{
    private readonly World _world = new(Nov(9));
    private readonly Habit _habit;

    public CompletionServiceTests()
    {
        _habit = _world.AddHabit("Зарядка", MonWedFri(), Nov(2));
    }

    [Fact]
    public async Task Mark_ScheduledPastDay_CreatesRecordAndRaisesEvents()
    {
        var service = _world.CreateCompletionService();
        var raised = new List<string>();
        service.HabitCompleted += (_, _) => raised.Add("completed");
        service.ProgressChanged += (_, _) => raised.Add("progress");

        await service.MarkCompletedAsync(_habit.Id, Nov(4));

        Assert.True(service.IsCompleted(_habit.Id, Nov(4)));
        Assert.Equal(new[] { "completed", "progress" }, raised);
    }

    [Fact]
    public async Task Mark_EventCarriesHabitIdAndDate()
    {
        var service = _world.CreateCompletionService();
        HabitRecordEventArgs? received = null;
        service.HabitCompleted += (_, args) => received = args;

        await service.MarkCompletedAsync(_habit.Id, Nov(9));

        Assert.NotNull(received);
        Assert.Equal(_habit.Id, received.HabitId);
        Assert.Equal(Nov(9), received.Date);
    }

    [Fact]
    public async Task Mark_Twice_ThrowsDuplicate()
    {
        var service = _world.CreateCompletionService();
        await service.MarkCompletedAsync(_habit.Id, Nov(4));

        await Assert.ThrowsAsync<DuplicateRecordException>(() => service.MarkCompletedAsync(_habit.Id, Nov(4)));
    }

    [Fact]
    public async Task Mark_FutureDay_IsRejected()
    {
        var service = _world.CreateCompletionService();
        await Assert.ThrowsAnyAsync<DomainException>(() => service.MarkCompletedAsync(_habit.Id, Nov(11)));
        Assert.False(service.IsCompleted(_habit.Id, Nov(11)));
    }

    [Fact]
    public async Task Mark_UnscheduledDay_IsRejected()
    {
        var service = _world.CreateCompletionService();
        await Assert.ThrowsAnyAsync<DomainException>(() => service.MarkCompletedAsync(_habit.Id, Nov(5)));
    }

    [Fact]
    public async Task Mark_BeforeStartDate_IsRejected()
    {
        var service = _world.CreateCompletionService();
        await Assert.ThrowsAnyAsync<DomainException>(() => service.MarkCompletedAsync(_habit.Id, new DateOnly(2026, 10, 30)));
    }

    [Fact]
    public async Task Mark_ArchivedHabit_IsRejected()
    {
        Habit archived = _world.AddHabit("Стара", MonWedFri(), Nov(2), HabitStatus.Archived);
        var service = _world.CreateCompletionService();

        await Assert.ThrowsAnyAsync<DomainException>(() => service.MarkCompletedAsync(archived.Id, Nov(4)));
    }

    [Fact]
    public async Task Mark_UnknownHabit_ThrowsNotFound()
    {
        var service = _world.CreateCompletionService();
        await Assert.ThrowsAsync<NotFoundException>(() => service.MarkCompletedAsync(Guid.NewGuid(), Nov(4)));
    }

    [Fact]
    public async Task Unmark_ExistingRecord_RemovesItAndRaisesEvents()
    {
        var service = _world.CreateCompletionService();
        await service.MarkCompletedAsync(_habit.Id, Nov(4));
        int revoked = 0;
        service.CompletionRevoked += (_, _) => revoked++;

        bool removed = await service.UnmarkAsync(_habit.Id, Nov(4));

        Assert.True(removed);
        Assert.False(service.IsCompleted(_habit.Id, Nov(4)));
        Assert.Equal(1, revoked);
    }

    [Fact]
    public async Task Unmark_MissingRecord_ReturnsFalseWithoutEvents()
    {
        var service = _world.CreateCompletionService();
        int raised = 0;
        service.CompletionRevoked += (_, _) => raised++;
        service.ProgressChanged += (_, _) => raised++;

        Assert.False(await service.UnmarkAsync(_habit.Id, Nov(4)));
        Assert.Equal(0, raised);
    }

    [Fact]
    public async Task Mark_StorageFailure_PropagatesAndRaisesNoEvents()
    {
        var service = _world.CreateCompletionService();
        _world.RecordRepo.FailWith = new StorageException("Диск недоступний", "records.json", null);
        int raised = 0;
        service.HabitCompleted += (_, _) => raised++;

        await Assert.ThrowsAsync<StorageException>(() => service.MarkCompletedAsync(_habit.Id, Nov(4)));
        Assert.Equal(0, raised);
    }

    [Fact]
    public async Task GetDayStatuses_ReflectsCompletedPendingAndMissed()
    {
        Habit daily = _world.AddHabit("Читання", new DailySchedule(), Nov(2));
        var service = _world.CreateCompletionService();
        await service.MarkCompletedAsync(daily.Id, Nov(9));

        var today = service.GetDayStatuses(Nov(9));

        Assert.Equal(DayStatus.Completed, today.Single(item => item.Habit.Id == daily.Id).Status);
        Assert.Equal(DayStatus.Pending, today.Single(item => item.Habit.Id == _habit.Id).Status);
    }
}

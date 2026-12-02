using HabitTracker.Domain.Entities;
using HabitTracker.Domain.Enums;
using HabitTracker.Domain.Exceptions;
using HabitTracker.Domain.Scheduling;
using HabitTracker.Tests.Support;
using Xunit;

namespace HabitTracker.Tests.Domain;

/// <summary>Сценарії HAB-1…HAB-9.</summary>
public class HabitTests
{
    [Fact] // HAB-1
    public void Constructor_TrimsName()
    {
        Habit habit = TestData.NewHabit(name: "  Читання  ");

        Assert.Equal("Читання", habit.Name);
    }

    [Theory] // HAB-2
    [InlineData("")]
    [InlineData("   ")]
    public void Constructor_EmptyOrWhitespaceName_ThrowsValidationException(string name)
    {
        var ex = Assert.Throws<ValidationException>(() => TestData.NewHabit(name: name));

        Assert.Equal("Name", ex.PropertyName);
    }

    [Fact] // HAB-2
    public void Constructor_NameLongerThan100_ThrowsValidationException()
    {
        var ex = Assert.Throws<ValidationException>(() => TestData.NewHabit(name: new string('а', 101)));

        Assert.Equal("Name", ex.PropertyName);
    }

    [Fact] // HAB-3
    public void Constructor_NameOfExactly100Characters_IsAccepted()
    {
        Habit habit = TestData.NewHabit(name: new string('а', 100));

        Assert.Equal(100, habit.Name.Length);
    }

    [Fact] // HAB-4
    public void Constructor_DescriptionLongerThan500_ThrowsValidationException()
    {
        Assert.Throws<ValidationException>(() =>
            new Habit("Читання", Guid.NewGuid(), new DailySchedule(), TestData.Nov(2), new string('а', 501)));
    }

    [Fact] // HAB-4
    public void Constructor_NullDescription_IsAccepted()
    {
        var habit = new Habit("Читання", Guid.NewGuid(), new DailySchedule(), TestData.Nov(2), null);

        Assert.Null(habit.Description);
    }

    [Fact] // HAB-5
    public void Constructor_EmptyCategoryId_ThrowsValidationException()
    {
        Assert.Throws<ValidationException>(() =>
            new Habit("Читання", Guid.Empty, new DailySchedule(), TestData.Nov(2)));
    }

    [Fact] // HAB-5
    public void Constructor_NullSchedule_ThrowsValidationException()
    {
        Assert.Throws<ValidationException>(() =>
            new Habit("Читання", Guid.NewGuid(), null!, TestData.Nov(2)));
    }

    [Fact] // HAB-6
    public void IsScheduledOn_DateBeforeStart_ReturnsFalse()
    {
        var habit = new Habit("Читання", Guid.NewGuid(), new DailySchedule(), TestData.Nov(9));

        Assert.False(habit.IsScheduledOn(TestData.Nov(8)));
        Assert.True(habit.IsScheduledOn(TestData.Nov(9)));
    }

    [Fact] // HAB-7
    public void Archive_Twice_ThrowsDomainException()
    {
        Habit habit = TestData.NewHabit();
        habit.Archive();

        Assert.Equal(HabitStatus.Archived, habit.Status);
        Assert.Throws<DomainException>(() => habit.Archive());
    }

    [Fact] // HAB-7
    public void Restore_ActiveHabit_ThrowsDomainException()
    {
        Habit habit = TestData.NewHabit();

        Assert.Throws<DomainException>(() => habit.Restore());
    }

    [Fact]
    public void Restore_ArchivedHabit_BecomesActive()
    {
        Habit habit = TestData.NewHabit();
        habit.Archive();

        habit.Restore();

        Assert.Equal(HabitStatus.Active, habit.Status);
    }

    [Fact]
    public void UpdateDetails_ValidValues_ChangesAllFields()
    {
        Habit habit = TestData.NewHabit();
        Guid newCategory = Guid.NewGuid();

        habit.UpdateDetails("Медитація", "Вранці", newCategory, new DailySchedule(), TestData.Nov(5));

        Assert.Equal("Медитація", habit.Name);
        Assert.Equal("Вранці", habit.Description);
        Assert.Equal(newCategory, habit.CategoryId);
        Assert.IsType<DailySchedule>(habit.Schedule);
        Assert.Equal(TestData.Nov(5), habit.StartDate);
    }

    [Fact] // HAB-8
    public void UpdateDetails_InvalidName_ThrowsAndLeavesHabitUnchanged()
    {
        Habit habit = TestData.NewHabit(name: "Читання");
        Guid originalCategory = habit.CategoryId;
        HabitSchedule originalSchedule = habit.Schedule;

        Assert.Throws<ValidationException>(() =>
            habit.UpdateDetails("   ", "Новий опис", Guid.NewGuid(), new DailySchedule(), TestData.Nov(5)));

        Assert.Equal("Читання", habit.Name);
        Assert.Null(habit.Description);
        Assert.Equal(originalCategory, habit.CategoryId);
        Assert.Same(originalSchedule, habit.Schedule);
        Assert.Equal(TestData.Nov(2), habit.StartDate);
    }

    [Fact] // HAB-9
    public void NewHabit_IsActiveWithIdAndUtcCreationTime()
    {
        Habit habit = TestData.NewHabit();

        Assert.Equal(HabitStatus.Active, habit.Status);
        Assert.NotEqual(Guid.Empty, habit.Id);
        Assert.Equal(DateTimeKind.Utc, habit.CreatedAtUtc.Kind);
    }

    [Fact]
    public void RestoreConstructor_KeepsStoredState()
    {
        Guid id = Guid.NewGuid();
        Guid categoryId = Guid.NewGuid();
        DateTime created = new(2026, 11, 1, 10, 0, 0, DateTimeKind.Utc);

        var habit = new Habit(id, "Читання", categoryId, TestData.MonWedFri(), TestData.Nov(2), "Опис",
            HabitStatus.Archived, created);

        Assert.Equal(id, habit.Id);
        Assert.Equal(HabitStatus.Archived, habit.Status);
        Assert.Equal(created, habit.CreatedAtUtc);
    }

    [Fact]
    public void RestoreConstructor_NonUtcCreationTime_ThrowsValidationException()
    {
        DateTime local = new(2026, 11, 1, 10, 0, 0, DateTimeKind.Local);

        Assert.Throws<ValidationException>(() =>
            new Habit(Guid.NewGuid(), "Читання", Guid.NewGuid(), new DailySchedule(), TestData.Nov(2), null,
                HabitStatus.Active, local));
    }

    [Theory] // DST-1…DST-8: звичка ПСП, початок 2.11, сьогодні 9.11
    [InlineData(3, false, DayStatus.NotScheduled)] // DST-1: вівторок
    [InlineData(4, true, DayStatus.Completed)] // DST-2
    [InlineData(6, false, DayStatus.Missed)] // DST-3
    [InlineData(9, false, DayStatus.Pending)] // DST-4
    [InlineData(9, true, DayStatus.Completed)] // DST-5
    [InlineData(11, false, DayStatus.Upcoming)] // DST-6
    [InlineData(1, false, DayStatus.NotScheduled)] // DST-7: до початку
    [InlineData(3, true, DayStatus.NotScheduled)] // DST-8: запис на незапланований день
    public void GetStatusOn_ReturnsExpectedStatus(int day, bool isCompleted, DayStatus expected)
    {
        Habit habit = TestData.NewHabit();

        DayStatus status = habit.GetStatusOn(TestData.Nov(day), isCompleted, today: TestData.Nov(9));

        Assert.Equal(expected, status);
    }

    [Fact] // REC-1
    public void CreateRecord_TodayScheduled_ReturnsRecord()
    {
        Habit habit = TestData.NewHabit();

        HabitRecord record = habit.CreateRecord(TestData.Nov(9), TestData.Nov(9), TestData.NowUtc());

        Assert.Equal(habit.Id, record.HabitId);
        Assert.Equal(TestData.Nov(9), record.Date);
        Assert.Equal(TestData.NowUtc(), record.CompletedAtUtc);
    }

    [Fact] // REC-2
    public void CreateRecord_PastScheduledDate_IsAllowed()
    {
        Habit habit = TestData.NewHabit();

        HabitRecord record = habit.CreateRecord(TestData.Nov(6), TestData.Nov(9), TestData.NowUtc());

        Assert.Equal(TestData.Nov(6), record.Date);
    }

    [Fact] // REC-3
    public void CreateRecord_FutureDate_ThrowsValidationException()
    {
        Habit habit = TestData.NewHabit();

        Assert.Throws<ValidationException>(() =>
            habit.CreateRecord(TestData.Nov(10), TestData.Nov(9), TestData.NowUtc()));
    }

    [Fact] // REC-4
    public void CreateRecord_NotScheduledDay_ThrowsValidationException()
    {
        Habit habit = TestData.NewHabit();

        Assert.Throws<ValidationException>(() =>
            habit.CreateRecord(TestData.Nov(3), TestData.Nov(9), TestData.NowUtc()));
    }

    [Fact] // REC-5
    public void CreateRecord_DateBeforeStart_ThrowsValidationException()
    {
        Habit habit = TestData.NewHabit();

        Assert.Throws<ValidationException>(() =>
            habit.CreateRecord(TestData.Nov(1), TestData.Nov(9), TestData.NowUtc()));
    }

    [Fact] // REC-6
    public void CreateRecord_ArchivedHabit_ThrowsDomainException()
    {
        Habit habit = TestData.NewHabit();
        habit.Archive();

        Assert.Throws<DomainException>(() =>
            habit.CreateRecord(TestData.Nov(9), TestData.Nov(9), TestData.NowUtc()));
    }
}

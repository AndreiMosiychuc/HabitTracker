using HabitTracker.Domain.Entities;
using HabitTracker.Domain.Exceptions;
using HabitTracker.Tests.Support;
using Xunit;

namespace HabitTracker.Tests.Domain;

/// <summary>Перевірки сутностей Category і HabitRecord.</summary>
public class CategoryAndRecordTests
{
    [Fact]
    public void Category_Constructor_TrimsNameAndGeneratesId()
    {
        var category = new Category("  Спорт  ");

        Assert.Equal("Спорт", category.Name);
        Assert.Equal(Category.DefaultColor, category.ColorHex);
        Assert.NotEqual(Guid.Empty, category.Id);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Category_EmptyName_ThrowsValidationException(string name)
    {
        Assert.Throws<ValidationException>(() => new Category(name));
    }

    [Fact]
    public void Category_NameLongerThan50_ThrowsValidationException()
    {
        Assert.Throws<ValidationException>(() => new Category(new string('а', 51)));
    }

    [Theory] // SRV-8
    [InlineData("red")]
    [InlineData("#12345")]
    [InlineData("#12345G")]
    [InlineData("123456")]
    public void Category_InvalidColor_ThrowsValidationException(string color)
    {
        Assert.Throws<ValidationException>(() => new Category("Спорт", color));
    }

    [Fact] // SRV-8
    public void Category_ValidMixedCaseColor_IsAccepted()
    {
        var category = new Category("Спорт", "#12ab9F");

        Assert.Equal("#12ab9F", category.ColorHex);
    }

    [Fact]
    public void Category_Rename_InvalidName_KeepsOldName()
    {
        var category = new Category("Спорт");

        Assert.Throws<ValidationException>(() => category.Rename("   "));

        Assert.Equal("Спорт", category.Name);
    }

    [Fact]
    public void Category_RenameAndChangeColor_UpdateValues()
    {
        var category = new Category("Спорт");

        category.Rename("Здоров'я");
        category.ChangeColor("#00FF00");

        Assert.Equal("Здоров'я", category.Name);
        Assert.Equal("#00FF00", category.ColorHex);
    }

    [Fact]
    public void HabitRecord_EmptyHabitId_ThrowsValidationException()
    {
        Assert.Throws<ValidationException>(() =>
            new HabitRecord(Guid.Empty, TestData.Nov(9), TestData.NowUtc()));
    }

    [Fact]
    public void HabitRecord_NonUtcTime_ThrowsValidationException()
    {
        DateTime local = new(2026, 11, 9, 8, 0, 0, DateTimeKind.Local);

        Assert.Throws<ValidationException>(() => new HabitRecord(Guid.NewGuid(), TestData.Nov(9), local));
    }

    [Fact]
    public void HabitRecord_ValidData_StoresValues()
    {
        Guid habitId = Guid.NewGuid();

        var record = new HabitRecord(habitId, TestData.Nov(9), TestData.NowUtc());

        Assert.Equal(habitId, record.HabitId);
        Assert.Equal(TestData.Nov(9), record.Date);
        Assert.NotEqual(Guid.Empty, record.Id);
    }
}

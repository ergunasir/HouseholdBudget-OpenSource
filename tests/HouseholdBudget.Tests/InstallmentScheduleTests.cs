using HouseholdBudget.Domain;
using Xunit;

namespace HouseholdBudget.Tests;

public sealed class InstallmentScheduleTests
{
    private static readonly decimal[] ExpectedAmounts = [33.33m, 33.33m, 33.34m];

    private static readonly DateOnly[] ExpectedDueDates =
    [
        new DateOnly(2025, 1, 31),
        new DateOnly(2025, 2, 28),
        new DateOnly(2025, 3, 31),
    ];

    private static readonly int[] ExpectedSequences = [1, 2, 3];

    [Fact]
    public void CreatePreservesTotalAndAnchorsEachDueDateToTheFirstMonth()
    {
        var schedule = InstallmentSchedule.Create(12, 100m, 3, new DateOnly(2025, 1, 31));

        Assert.Equal(ExpectedAmounts, schedule.Select(item => item.Amount));
        Assert.Equal(ExpectedDueDates, schedule.Select(item => item.DueDate));
        Assert.Equal(100m, schedule.Sum(item => item.Amount));
        Assert.Equal(ExpectedSequences, schedule.Select(item => item.Sequence));
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(100, 0)]
    [InlineData(100, 601)]
    public void CreateRejectsInvalidAmountsOrCounts(decimal amount, int count)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            InstallmentSchedule.Create(1, amount, count, new DateOnly(2025, 1, 1)));
    }

    [Fact]
    public void CreateRejectsSchedulesThatCannotBeDividedIntoPositiveMinorUnits()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            InstallmentSchedule.Create(1, 0.02m, 3, new DateOnly(2025, 1, 1)));
    }
}

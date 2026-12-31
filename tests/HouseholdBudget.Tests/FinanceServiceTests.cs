using HouseholdBudget.Application;
using HouseholdBudget.Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace HouseholdBudget.Tests;

public sealed class FinanceServiceTests
{
    [Fact]
    public async Task PaymentsTrackPartialSettlementAndTheSqliteModelCreatesExpectedTables()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<HouseholdDbContext>().UseSqlite(connection).Options;
        await using var database = new HouseholdDbContext(options);
        await database.Database.EnsureCreatedAsync();

        var tables = database.Model.GetEntityTypes()
            .Select(entity => entity.GetTableName()!)
            .ToHashSet(StringComparer.Ordinal);
        Assert.Contains("Households", tables);
        Assert.Contains("InstallmentPlans", tables);
        Assert.Contains("Installments", tables);
        Assert.Contains("CreditCards", tables);
        Assert.Contains("CardStatements", tables);
        Assert.Contains("CardPayments", tables);
        Assert.Contains("SharedBalances", tables);
        Assert.Contains("BalancePayments", tables);

        var finance = new FinanceService(database);
        var household = await finance.CreateHouseholdAsync("Test household", "EUR");
        var debtor = await finance.AddPersonAsync(household.Id, "Person A");
        var creditor = await finance.AddPersonAsync(household.Id, "Person B");
        var firstDueDate = DateOnly.FromDateTime(DateTime.Today.AddMonths(1));
        await finance.CreateInstallmentPlanAsync(household.Id, "Test plan", 100m, 3, firstDueDate, "EUR");
        var installments = await finance.GetInstallmentsAsync(household.Id);
        Assert.Equal(3, installments.Count);
        await finance.MarkInstallmentPaidAsync(installments[0].Id);
        var dashboard = await finance.GetDashboardAsync(household.Id);
        Assert.Equal(2, dashboard.NextInstallments.Count);
        Assert.Equal(66.67m, dashboard.UpcomingInstallments);

        await finance.AddBalanceAsync(household.Id, debtor, creditor, "Synthetic test", 60m, "EUR");
        var balance = Assert.Single(await finance.GetBalancesAsync(household.Id));

        var paymentDate = new DateOnly(2025, 1, 10);
        await finance.PayBalanceAsync(balance.Id, 25m, paymentDate);

        var updated = Assert.Single(await finance.GetBalancesAsync(household.Id));
        Assert.Equal(60m, updated.Amount);
        Assert.Equal(35m, updated.Remaining);
        Assert.Equal(new PaymentRecord(25m, paymentDate), Assert.Single(updated.Payments));
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => finance.PayBalanceAsync(balance.Id, 36m, paymentDate));
        await Assert.ThrowsAsync<ArgumentException>(() =>
            finance.AddBalanceAsync(household.Id, debtor, creditor, "Currency mismatch", 10m, "USD"));

        await finance.AddCardAsync(household.Id, "Test card", "EUR");
        var card = Assert.Single(await finance.GetCardsAsync(household.Id));
        await finance.AddStatementAsync(card.Id, "2025-01", new DateOnly(2025, 1, 25), new DateOnly(2025, 2, 15), 80m);
        var statement = Assert.Single(await finance.GetStatementsAsync(household.Id));
        await finance.PayStatementAsync(statement.Id, 30m, paymentDate);

        var updatedStatement = Assert.Single(await finance.GetStatementsAsync(household.Id));
        Assert.Equal(50m, updatedStatement.Remaining);
        Assert.Equal(new PaymentRecord(30m, paymentDate), Assert.Single(updatedStatement.Payments));
    }
}

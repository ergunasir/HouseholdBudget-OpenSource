namespace HouseholdBudget.Application;

public sealed record FinanceDashboard(
    int PeopleCount,
    decimal UpcomingInstallments,
    decimal OpenCardStatements,
    decimal OpenSharedBalances,
    IReadOnlyList<InstallmentRow> NextInstallments)
{
    public static FinanceDashboard Empty { get; } = new(0, 0, 0, 0, []);
}

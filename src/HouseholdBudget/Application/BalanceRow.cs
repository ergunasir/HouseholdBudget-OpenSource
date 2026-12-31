namespace HouseholdBudget.Application;

public sealed record BalanceRow(
    int Id,
    string Description,
    string DebtorName,
    string CreditorName,
    decimal Amount,
    decimal Remaining,
    IReadOnlyList<PaymentRecord> Payments);

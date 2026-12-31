namespace HouseholdBudget.Application;

public sealed record StatementRow(
    int Id,
    string CardName,
    string Month,
    DateOnly DueDate,
    decimal Amount,
    decimal Remaining,
    IReadOnlyList<PaymentRecord> Payments);

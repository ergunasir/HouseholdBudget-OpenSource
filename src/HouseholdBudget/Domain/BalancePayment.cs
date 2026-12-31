namespace HouseholdBudget.Domain;

public sealed class BalancePayment
{
    public int Id { get; set; }

    public int SharedBalanceId { get; set; }

    public decimal Amount { get; set; }

    public DateOnly PaymentDate { get; set; }

    public SharedBalance Balance { get; set; } = null!;
}

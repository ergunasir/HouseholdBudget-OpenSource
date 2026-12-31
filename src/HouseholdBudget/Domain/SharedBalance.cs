namespace HouseholdBudget.Domain;

public sealed class SharedBalance
{
    public int Id { get; set; }

    public int HouseholdId { get; set; }

    public int DebtorId { get; set; }

    public int CreditorId { get; set; }

    public required string Description { get; set; }

    public required string Currency { get; set; }

    public decimal Amount { get; set; }

    public Person Debtor { get; set; } = null!;

    public Person Creditor { get; set; } = null!;

    public Household Household { get; set; } = null!;

    public ICollection<BalancePayment> Payments { get; } = new List<BalancePayment>();
}

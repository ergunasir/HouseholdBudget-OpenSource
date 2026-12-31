namespace HouseholdBudget.Domain;

public sealed class CreditCard
{
    public int Id { get; set; }

    public int HouseholdId { get; set; }

    public required string Name { get; set; }

    public required string Currency { get; set; }

    public Household Household { get; set; } = null!;

    public ICollection<CardStatement> Statements { get; } = new List<CardStatement>();
}

namespace HouseholdBudget.Domain;

public sealed class InstallmentPlan
{
    public int Id { get; set; }

    public int HouseholdId { get; set; }

    public required string Name { get; set; }

    public required string Currency { get; set; }

    public decimal TotalAmount { get; set; }

    public int InstallmentCount { get; set; }

    public Household Household { get; set; } = null!;

    public ICollection<Installment> Installments { get; } = new List<Installment>();
}

namespace HouseholdBudget.Domain;

public sealed class Household
{
    public int Id { get; set; }

    public required string Name { get; set; }

    public required string Currency { get; set; }

    public ICollection<Person> People { get; } = new List<Person>();

    public ICollection<InstallmentPlan> InstallmentPlans { get; } = new List<InstallmentPlan>();

    public ICollection<CreditCard> CreditCards { get; } = new List<CreditCard>();

    public ICollection<SharedBalance> SharedBalances { get; } = new List<SharedBalance>();
}

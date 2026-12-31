namespace HouseholdBudget.Domain;

public sealed class Person
{
    public int Id { get; set; }

    public int HouseholdId { get; set; }

    public required string Name { get; set; }

    public Household Household { get; set; } = null!;
}

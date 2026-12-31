namespace HouseholdBudget.Domain;

public sealed class CardPayment
{
    public int Id { get; set; }

    public int CardStatementId { get; set; }

    public decimal Amount { get; set; }

    public DateOnly PaymentDate { get; set; }

    public CardStatement Statement { get; set; } = null!;
}

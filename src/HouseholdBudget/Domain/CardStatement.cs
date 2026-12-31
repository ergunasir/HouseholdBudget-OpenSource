namespace HouseholdBudget.Domain;

public sealed class CardStatement
{
    public int Id { get; set; }

    public int CreditCardId { get; set; }

    public required string Month { get; set; }

    public DateOnly ClosingDate { get; set; }

    public DateOnly DueDate { get; set; }

    public decimal Amount { get; set; }

    public CreditCard CreditCard { get; set; } = null!;

    public ICollection<CardPayment> Payments { get; } = new List<CardPayment>();
}

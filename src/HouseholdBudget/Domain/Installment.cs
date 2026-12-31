namespace HouseholdBudget.Domain;

public sealed class Installment
{
    public int Id { get; set; }

    public int InstallmentPlanId { get; set; }

    public int Sequence { get; set; }

    public DateOnly DueDate { get; set; }

    public decimal Amount { get; set; }

    public decimal AmountPaid { get; set; }

    public DateOnly? PaidDate { get; set; }

    public InstallmentPlan Plan { get; set; } = null!;
}

namespace HouseholdBudget.Domain;

public static class InstallmentSchedule
{
    public static IReadOnlyList<Installment> Create(int planId, decimal totalAmount, int count, DateOnly firstDueDate)
    {
        if (totalAmount <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(totalAmount), "Total amount must be greater than zero.");
        }

        if (count is < 1 or > 600)
        {
            throw new ArgumentOutOfRangeException(nameof(count), "Installment count must be between 1 and 600.");
        }

        if (decimal.Round(totalAmount, 2, MidpointRounding.AwayFromZero) != totalAmount)
        {
            throw new ArgumentOutOfRangeException(nameof(totalAmount), "Total amount cannot have more than two decimal places.");
        }

        var regularAmount = decimal.Round(totalAmount / count, 2, MidpointRounding.AwayFromZero);
        var finalAmount = totalAmount - (regularAmount * (count - 1));
        if (finalAmount <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(totalAmount), "Total amount is too small for the selected installment count.");
        }

        var installments = new List<Installment>(count);
        for (var index = 0; index < count; index++)
        {
            installments.Add(new Installment
            {
                InstallmentPlanId = planId,
                Sequence = index + 1,
                DueDate = firstDueDate.AddMonths(index),
                Amount = index == count - 1 ? finalAmount : regularAmount,
            });
        }

        return installments;
    }
}

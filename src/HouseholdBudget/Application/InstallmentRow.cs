namespace HouseholdBudget.Application;

public sealed record InstallmentRow(int Id, string PlanName, DateOnly DueDate, decimal Amount, bool IsPaid);

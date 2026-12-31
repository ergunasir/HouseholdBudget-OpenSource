using HouseholdBudget.Domain;
using HouseholdBudget.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace HouseholdBudget.Application;

public sealed class FinanceService(HouseholdDbContext database)
{
    public Task<Household?> GetFirstHouseholdAsync() =>
        database.Households.AsNoTracking().OrderBy(household => household.Id).FirstOrDefaultAsync();

    public async Task<Household> CreateHouseholdAsync(string name, string currency)
    {
        var household = new Household { Name = Required(name, nameof(name)), Currency = Currency(currency) };
        database.Households.Add(household);
        await database.SaveChangesAsync();
        return household;
    }

    public async Task<int> AddPersonAsync(int householdId, string name)
    {
        await RequireHousehold(householdId);
        var person = new Person { HouseholdId = householdId, Name = Required(name, nameof(name)) };
        database.People.Add(person);
        await database.SaveChangesAsync();
        return person.Id;
    }

    public Task<List<Person>> GetPeopleAsync(int householdId) =>
        database.People.AsNoTracking().Where(person => person.HouseholdId == householdId).OrderBy(person => person.Name).ToListAsync();

    public async Task CreateInstallmentPlanAsync(int householdId, string name, decimal totalAmount, int count, DateOnly firstDueDate, string currency)
    {
        var household = await RequireHousehold(householdId);
        var planCurrency = Currency(currency);
        EnsureHouseholdCurrency(household, planCurrency);
        var plan = new InstallmentPlan
        {
            HouseholdId = householdId,
            Name = Required(name, nameof(name)),
            Currency = planCurrency,
            TotalAmount = totalAmount,
            InstallmentCount = count,
        };
        var schedule = InstallmentSchedule.Create(0, totalAmount, count, firstDueDate);
        foreach (var installment in schedule)
        {
            installment.Plan = plan;
            plan.Installments.Add(installment);
        }

        database.InstallmentPlans.Add(plan);
        await database.SaveChangesAsync();
    }

    public async Task<List<InstallmentRow>> GetInstallmentsAsync(int householdId)
    {
        var installments = await database.Installments.AsNoTracking()
            .Include(item => item.Plan)
            .Where(item => item.Plan.HouseholdId == householdId)
            .ToListAsync();
        return installments.OrderBy(item => item.DueDate)
            .Select(item => new InstallmentRow(item.Id, item.Plan.Name, item.DueDate, item.Amount, item.AmountPaid >= item.Amount))
            .ToList();
    }

    public async Task MarkInstallmentPaidAsync(int installmentId)
    {
        var installment = await database.Installments.FindAsync(installmentId)
            ?? throw new InvalidOperationException("Installment was not found.");
        if (installment.AmountPaid < installment.Amount)
        {
            installment.AmountPaid = installment.Amount;
            installment.PaidDate = DateOnly.FromDateTime(DateTime.Today);
            await database.SaveChangesAsync();
        }
    }

    public async Task AddCardAsync(int householdId, string name, string currency)
    {
        var household = await RequireHousehold(householdId);
        var cardCurrency = Currency(currency);
        EnsureHouseholdCurrency(household, cardCurrency);
        database.CreditCards.Add(new CreditCard
        {
            HouseholdId = householdId,
            Name = Required(name, nameof(name)),
            Currency = cardCurrency,
        });
        await database.SaveChangesAsync();
    }

    public Task<List<CardRow>> GetCardsAsync(int householdId) =>
        database.CreditCards.AsNoTracking()
            .Where(card => card.HouseholdId == householdId)
            .OrderBy(card => card.Name)
            .Select(card => new CardRow(card.Id, card.Name, card.Currency))
            .ToListAsync();

    public async Task AddStatementAsync(int cardId, string month, DateOnly closingDate, DateOnly dueDate, decimal amount)
    {
        var card = await database.CreditCards.FindAsync(cardId)
            ?? throw new InvalidOperationException("Credit card was not found.");
        if (!System.Text.RegularExpressions.Regex.IsMatch(month, @"^\d{4}-(0[1-9]|1[0-2])$", System.Text.RegularExpressions.RegexOptions.CultureInvariant)
            || amount <= 0 || dueDate < closingDate)
        {
            throw new ArgumentOutOfRangeException(nameof(amount), "Statement details are invalid.");
        }

        database.CardStatements.Add(new CardStatement
        {
            CreditCardId = card.Id,
            Month = month,
            ClosingDate = closingDate,
            DueDate = dueDate,
            Amount = amount,
        });
        await database.SaveChangesAsync();
    }

    public async Task<List<StatementRow>> GetStatementsAsync(int householdId)
    {
        var statements = await database.CardStatements.AsNoTracking()
            .Include(item => item.CreditCard)
            .Include(item => item.Payments)
            .Where(item => item.CreditCard.HouseholdId == householdId)
            .OrderByDescending(item => item.Month)
            .ToListAsync();
        return statements.Select(item => new StatementRow(
            item.Id,
            item.CreditCard.Name,
            item.Month,
            item.DueDate,
            item.Amount,
            item.Amount - item.Payments.Sum(payment => payment.Amount),
            item.Payments.OrderBy(payment => payment.PaymentDate)
                .Select(payment => new PaymentRecord(payment.Amount, payment.PaymentDate)).ToList())).ToList();
    }

    public async Task PayStatementAsync(int statementId, decimal amount, DateOnly paymentDate)
    {
        var statement = await database.CardStatements.Include(item => item.Payments).FirstOrDefaultAsync(item => item.Id == statementId)
            ?? throw new InvalidOperationException("Card statement was not found.");
        var remaining = statement.Amount - statement.Payments.Sum(payment => payment.Amount);
        ValidatePayment(amount, remaining);
        statement.Payments.Add(new CardPayment { Amount = amount, PaymentDate = paymentDate });
        await database.SaveChangesAsync();
    }

    public async Task AddBalanceAsync(int householdId, int debtorId, int creditorId, string description, decimal amount, string currency)
    {
        var household = await RequireHousehold(householdId);
        if (debtorId == creditorId)
        {
            throw new ArgumentException("The debtor and creditor must be different people.");
        }

        var peopleIds = await database.People.Where(person => person.HouseholdId == householdId && (person.Id == debtorId || person.Id == creditorId))
            .Select(person => person.Id).ToListAsync();
        if (peopleIds.Count != 2)
        {
            throw new ArgumentException("Both people must belong to the selected household.");
        }

        if (amount <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(amount), "Amount must be greater than zero.");
        }

        var balanceCurrency = Currency(currency);
        EnsureHouseholdCurrency(household, balanceCurrency);
        database.SharedBalances.Add(new SharedBalance
        {
            HouseholdId = householdId,
            DebtorId = debtorId,
            CreditorId = creditorId,
            Description = Required(description, nameof(description)),
            Amount = amount,
            Currency = balanceCurrency,
        });
        await database.SaveChangesAsync();
    }

    public async Task<List<BalanceRow>> GetBalancesAsync(int householdId)
    {
        var balances = await database.SharedBalances.AsNoTracking()
            .Include(item => item.Debtor)
            .Include(item => item.Creditor)
            .Include(item => item.Payments)
            .Where(item => item.HouseholdId == householdId)
            .OrderByDescending(item => item.Id)
            .ToListAsync();
        return balances.Select(item => new BalanceRow(
            item.Id,
            item.Description,
            item.Debtor.Name,
            item.Creditor.Name,
            item.Amount,
            item.Amount - item.Payments.Sum(payment => payment.Amount),
            item.Payments.OrderBy(payment => payment.PaymentDate)
                .Select(payment => new PaymentRecord(payment.Amount, payment.PaymentDate)).ToList())).ToList();
    }

    public async Task PayBalanceAsync(int balanceId, decimal amount, DateOnly paymentDate)
    {
        var balance = await database.SharedBalances.Include(item => item.Payments).FirstOrDefaultAsync(item => item.Id == balanceId)
            ?? throw new InvalidOperationException("Shared balance was not found.");
        var remaining = balance.Amount - balance.Payments.Sum(payment => payment.Amount);
        ValidatePayment(amount, remaining);
        balance.Payments.Add(new BalancePayment { Amount = amount, PaymentDate = paymentDate });
        await database.SaveChangesAsync();
    }

    public async Task<FinanceDashboard> GetDashboardAsync(int householdId)
    {
        var peopleCount = await database.People.CountAsync(person => person.HouseholdId == householdId);
        var today = DateOnly.FromDateTime(DateTime.Today);
        var installments = await database.Installments.AsNoTracking()
            .Include(item => item.Plan)
            .Where(item => item.Plan.HouseholdId == householdId)
            .ToListAsync();
        var upcoming = installments
            .Where(item => item.AmountPaid < item.Amount && item.DueDate >= today)
            .OrderBy(item => item.DueDate)
            .Select(item => new InstallmentRow(item.Id, item.Plan.Name, item.DueDate, item.Amount, false))
            .ToList();
        var statements = await database.CardStatements.AsNoTracking()
            .Include(item => item.Payments)
            .Where(item => item.CreditCard.HouseholdId == householdId)
            .ToListAsync();
        var balances = await database.SharedBalances.AsNoTracking()
            .Include(item => item.Payments)
            .Where(item => item.HouseholdId == householdId)
            .ToListAsync();
        return new FinanceDashboard(
            peopleCount,
            upcoming.Sum(item => item.Amount),
            statements.Sum(item => Math.Max(0, item.Amount - item.Payments.Sum(payment => payment.Amount))),
            balances.Sum(item => Math.Max(0, item.Amount - item.Payments.Sum(payment => payment.Amount))),
            upcoming.Take(8).ToList());
    }

    private async Task<Household> RequireHousehold(int householdId)
    {
        return await database.Households.FindAsync(householdId)
            ?? throw new InvalidOperationException("Household was not found.");
    }

    private static void EnsureHouseholdCurrency(Household household, string currency)
    {
        if (!household.Currency.Equals(currency, StringComparison.Ordinal))
        {
            throw new ArgumentException("All amounts must use the household currency.", nameof(currency));
        }
    }

    private static void ValidatePayment(decimal amount, decimal remaining)
    {
        if (amount <= 0 || amount > remaining)
        {
            throw new ArgumentOutOfRangeException(nameof(amount), "Payment must be greater than zero and no more than the remaining balance.");
        }
    }

    private static string Required(string value, string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value, name);
        return value.Trim();
    }

    private static string Currency(string value)
    {
        if (value.Length != 3 || value.Any(character => !char.IsAsciiLetter(character)))
        {
            throw new ArgumentException("Currency must be a three-letter code.", nameof(value));
        }

        return value.ToUpperInvariant();
    }
}

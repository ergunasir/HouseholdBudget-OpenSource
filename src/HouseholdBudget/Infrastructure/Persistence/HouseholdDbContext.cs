using HouseholdBudget.Domain;
using Microsoft.EntityFrameworkCore;

namespace HouseholdBudget.Infrastructure.Persistence;

public sealed class HouseholdDbContext(DbContextOptions<HouseholdDbContext> options) : DbContext(options)
{
    public DbSet<Household> Households => Set<Household>();

    public DbSet<Person> People => Set<Person>();

    public DbSet<InstallmentPlan> InstallmentPlans => Set<InstallmentPlan>();

    public DbSet<Installment> Installments => Set<Installment>();

    public DbSet<CreditCard> CreditCards => Set<CreditCard>();

    public DbSet<CardStatement> CardStatements => Set<CardStatement>();

    public DbSet<CardPayment> CardPayments => Set<CardPayment>();

    public DbSet<SharedBalance> SharedBalances => Set<SharedBalance>();

    public DbSet<BalancePayment> BalancePayments => Set<BalancePayment>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Household>(entity =>
        {
            entity.Property(item => item.Name).HasMaxLength(120).IsRequired();
            entity.Property(item => item.Currency).HasMaxLength(3).IsRequired();
        });
        modelBuilder.Entity<Person>(entity =>
        {
            entity.Property(item => item.Name).HasMaxLength(120).IsRequired();
            entity.HasOne(item => item.Household).WithMany(item => item.People).HasForeignKey(item => item.HouseholdId).OnDelete(DeleteBehavior.Cascade);
        });
        modelBuilder.Entity<InstallmentPlan>(entity =>
        {
            entity.Property(item => item.Name).HasMaxLength(160).IsRequired();
            entity.Property(item => item.Currency).HasMaxLength(3).IsRequired();
            entity.Property(item => item.TotalAmount).HasPrecision(18, 2);
            entity.HasOne(item => item.Household).WithMany(item => item.InstallmentPlans).HasForeignKey(item => item.HouseholdId).OnDelete(DeleteBehavior.Cascade);
        });
        modelBuilder.Entity<Installment>(entity =>
        {
            entity.Property(item => item.Amount).HasPrecision(18, 2);
            entity.Property(item => item.AmountPaid).HasPrecision(18, 2);
            entity.HasIndex(item => new { item.InstallmentPlanId, item.Sequence }).IsUnique();
            entity.HasOne(item => item.Plan).WithMany(item => item.Installments).HasForeignKey(item => item.InstallmentPlanId).OnDelete(DeleteBehavior.Cascade);
        });
        modelBuilder.Entity<CreditCard>(entity =>
        {
            entity.Property(item => item.Name).HasMaxLength(120).IsRequired();
            entity.Property(item => item.Currency).HasMaxLength(3).IsRequired();
            entity.HasOne(item => item.Household).WithMany(item => item.CreditCards).HasForeignKey(item => item.HouseholdId).OnDelete(DeleteBehavior.Cascade);
        });
        modelBuilder.Entity<CardStatement>(entity =>
        {
            entity.Property(item => item.Month).HasMaxLength(7).IsRequired();
            entity.Property(item => item.Amount).HasPrecision(18, 2);
            entity.HasIndex(item => new { item.CreditCardId, item.Month }).IsUnique();
            entity.HasOne(item => item.CreditCard).WithMany(item => item.Statements).HasForeignKey(item => item.CreditCardId).OnDelete(DeleteBehavior.Cascade);
        });
        modelBuilder.Entity<CardPayment>(entity =>
        {
            entity.Property(item => item.Amount).HasPrecision(18, 2);
            entity.HasOne(item => item.Statement).WithMany(item => item.Payments).HasForeignKey(item => item.CardStatementId).OnDelete(DeleteBehavior.Cascade);
        });
        modelBuilder.Entity<SharedBalance>(entity =>
        {
            entity.Property(item => item.Description).HasMaxLength(200).IsRequired();
            entity.Property(item => item.Currency).HasMaxLength(3).IsRequired();
            entity.Property(item => item.Amount).HasPrecision(18, 2);
            entity.HasOne(item => item.Household).WithMany(item => item.SharedBalances).HasForeignKey(item => item.HouseholdId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(item => item.Debtor).WithMany().HasForeignKey(item => item.DebtorId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(item => item.Creditor).WithMany().HasForeignKey(item => item.CreditorId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<BalancePayment>(entity =>
        {
            entity.Property(item => item.Amount).HasPrecision(18, 2);
            entity.HasOne(item => item.Balance).WithMany(item => item.Payments).HasForeignKey(item => item.SharedBalanceId).OnDelete(DeleteBehavior.Cascade);
        });
    }
}

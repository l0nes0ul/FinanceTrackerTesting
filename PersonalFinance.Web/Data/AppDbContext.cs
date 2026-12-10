using Microsoft.EntityFrameworkCore;
using PersonalFinance.Web.Models;

namespace PersonalFinance.Web.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
        {
        }

        public DbSet<Account> Accounts => Set<Account>();
        public DbSet<Category> Categories => Set<Category>();
        public DbSet<Transaction> Transactions => Set<Transaction>();
        public DbSet<SavingsGoal> SavingsGoals => Set<SavingsGoal>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<Account>(entity =>
            {
                entity.Property(a => a.Balance).HasPrecision(18, 2);
                entity.HasIndex(a => a.Name).IsUnique();
            });

            modelBuilder.Entity<Category>(entity =>
            {
                entity.Property(c => c.MonthlyLimit).HasPrecision(18, 2);
                entity.HasIndex(c => new { c.Name, c.Type }).IsUnique();
            });

            modelBuilder.Entity<Transaction>(entity =>
            {
                entity.Property(t => t.Amount).HasPrecision(18, 2);

                entity.HasOne(t => t.Account)
                    .WithMany(a => a.Transactions)
                    .HasForeignKey(t => t.AccountId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(t => t.Category)
                    .WithMany(c => c.Transactions)
                    .HasForeignKey(t => t.CategoryId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<SavingsGoal>(entity =>
            {
                entity.Property(g => g.TargetAmount).HasPrecision(18, 2);
                entity.Property(g => g.CurrentAmount).HasPrecision(18, 2);

                entity.HasOne(g => g.Account)
                    .WithMany(a => a.SavingsGoals)
                    .HasForeignKey(g => g.AccountId)
                    .OnDelete(DeleteBehavior.Restrict);
            });
        }
    }
}
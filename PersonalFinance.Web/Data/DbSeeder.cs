using Microsoft.EntityFrameworkCore;
using PersonalFinance.Web.Models;
using PersonalFinance.Web.Models.Enums;

namespace PersonalFinance.Web.Data
{
    public static class DbSeeder
    {
        public static async Task SeedAsync(AppDbContext context)
        {
            if (await context.Accounts.AnyAsync())
            {
                return;
            }

            var cardAccount = new Account { Name = "Main Card", Type = AccountType.Card, Balance = 18500m };
            var cashAccount = new Account { Name = "Cash Wallet", Type = AccountType.Cash, Balance = 3200m };
            var savingsAccount = new Account { Name = "Savings Vault", Type = AccountType.Savings, Balance = 25000m };

            context.Accounts.AddRange(cardAccount, cashAccount, savingsAccount);

            var salaryCategory = new Category { Name = "Salary", Type = CategoryType.Income };
            var freelanceCategory = new Category { Name = "Freelance", Type = CategoryType.Income };
            var foodCategory = new Category { Name = "Groceries", Type = CategoryType.Expense, MonthlyLimit = 6000m };
            var transportCategory = new Category { Name = "Transport", Type = CategoryType.Expense, MonthlyLimit = 1500m };
            var entertainmentCategory = new Category { Name = "Entertainment", Type = CategoryType.Expense, MonthlyLimit = 2000m };

            context.Categories.AddRange(
                salaryCategory,
                freelanceCategory,
                foodCategory,
                transportCategory,
                entertainmentCategory);

            await context.SaveChangesAsync();

            var monthStart = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);

            var transactions = new List<Transaction>
            {
                new()
                {
                    AccountId = cardAccount.Id,
                    CategoryId = salaryCategory.Id,
                    Amount = 25000m,
                    Date = monthStart,
                    Description = "Monthly salary"
                },
                new()
                {
                    AccountId = cardAccount.Id,
                    CategoryId = foodCategory.Id,
                    Amount = 4200m,
                    Date = DateTime.Today,
                    Description = "Supermarket weekly groceries"
                },
                new()
                {
                    AccountId = cashAccount.Id,
                    CategoryId = transportCategory.Id,
                    Amount = 800m,
                    Date = DateTime.Today,
                    Description = "Public transit pass and rides"
                },
                new()
                {
                    AccountId = cardAccount.Id,
                    CategoryId = entertainmentCategory.Id,
                    Amount = 2300m,
                    Date = DateTime.Today,
                    Description = "Movies and dinner with friends"
                }
            };

            context.Transactions.AddRange(transactions);
            await context.SaveChangesAsync();
        }
    }
}
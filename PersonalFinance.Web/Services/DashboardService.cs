using PersonalFinance.Web.Models.Enums;
using PersonalFinance.Web.Repositories.Interfaces;
using PersonalFinance.Web.Services.Interfaces;
using PersonalFinance.Web.Services.Models;

namespace PersonalFinance.Web.Services
{
    public class DashboardService : IDashboardService
    {
        private readonly IAccountRepository _accountRepository;
        private readonly ICategoryRepository _categoryRepository;
        private readonly ITransactionRepository _transactionRepository;

        public DashboardService(
            IAccountRepository accountRepository,
            ICategoryRepository categoryRepository,
            ITransactionRepository transactionRepository)
        {
            _accountRepository = accountRepository;
            _categoryRepository = categoryRepository;
            _transactionRepository = transactionRepository;
        }

        public async Task<DashboardSummary> GetSummaryAsync(int year, int month)
        {
            if (year < 2000 || year > 2100)
            {
                throw new ArgumentOutOfRangeException(nameof(year), "Year must be between 2000 and 2100.");
            }

            if (month < 1 || month > 12)
            {
                throw new ArgumentOutOfRangeException(nameof(month), "Month must be between 1 and 12.");
            }

            var activeAccounts = (await _accountRepository.GetAllAsync(includeArchived: false)).ToList();
            var monthlyTransactions = (await _transactionRepository.GetByMonthAsync(year, month)).ToList();
            var expenseCategories = (await _categoryRepository.GetAllAsync(CategoryType.Expense)).ToList();
            var recentTransactions = (await _transactionRepository.GetRecentAsync(5)).ToList();

            var monthlyIncome = monthlyTransactions
                .Where(t => t.Category?.Type == CategoryType.Income)
                .Sum(t => t.Amount);

            var monthlyExpense = monthlyTransactions
                .Where(t => t.Category?.Type == CategoryType.Expense)
                .Sum(t => t.Amount);

            var spentByCategory = monthlyTransactions
                .Where(t => t.Category?.Type == CategoryType.Expense)
                .GroupBy(t => t.CategoryId)
                .ToDictionary(g => g.Key, g => g.Sum(t => t.Amount));

            var budgetStatuses = expenseCategories
                .Where(c => c.MonthlyLimit.HasValue && c.MonthlyLimit.Value > 0)
                .Select(category =>
                {
                    var limit = category.MonthlyLimit!.Value;
                    var spent = spentByCategory.GetValueOrDefault(category.Id, 0m);
                    var usagePercentage = Math.Round((spent / limit) * 100m, 1);

                    return new CategoryBudgetStatus
                    {
                        CategoryId = category.Id,
                        CategoryName = category.Name,
                        MonthlyLimit = limit,
                        SpentAmount = spent,
                        RemainingAmount = limit - spent,
                        UsagePercentage = usagePercentage,
                        IsExceeded = spent > limit
                    };
                })
                .OrderByDescending(b => b.UsagePercentage)
                .ToList();

            return new DashboardSummary
            {
                Year = year,
                Month = month,
                TotalBalance = activeAccounts.Sum(a => a.Balance),
                ActiveAccountsCount = activeAccounts.Count,
                MonthlyIncome = monthlyIncome,
                MonthlyExpense = monthlyExpense,
                MonthlyNet = monthlyIncome - monthlyExpense,
                BudgetStatuses = budgetStatuses,
                RecentTransactions = recentTransactions
            };
        }
    }
}
using PersonalFinance.Web.Models;

namespace PersonalFinance.Web.Services.Models
{
    public class DashboardSummary
    {
        public int Year { get; set; }
        public int Month { get; set; }
        public decimal TotalBalance { get; set; }
        public int ActiveAccountsCount { get; set; }
        public decimal MonthlyIncome { get; set; }
        public decimal MonthlyExpense { get; set; }
        public decimal MonthlyNet { get; set; }
        public List<CategoryBudgetStatus> BudgetStatuses { get; set; } = new();
        public List<Transaction> RecentTransactions { get; set; } = new();
    }
}
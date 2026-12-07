using PersonalFinance.Web.Models;

namespace PersonalFinance.Web.Services.Models
{
    public class TransactionOperationResult
    {
        public Transaction Transaction { get; set; } = null!;
        public bool BudgetLimitExceeded { get; set; }
        public string? BudgetWarningMessage { get; set; }
    }
}
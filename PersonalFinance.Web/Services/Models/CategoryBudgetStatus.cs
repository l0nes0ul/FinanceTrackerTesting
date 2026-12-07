namespace PersonalFinance.Web.Services.Models
{
    public class CategoryBudgetStatus
    {
        public int CategoryId { get; set; }
        public string CategoryName { get; set; } = string.Empty;
        public decimal MonthlyLimit { get; set; }
        public decimal SpentAmount { get; set; }
        public decimal RemainingAmount { get; set; }
        public decimal UsagePercentage { get; set; }
        public bool IsExceeded { get; set; }
    }
}
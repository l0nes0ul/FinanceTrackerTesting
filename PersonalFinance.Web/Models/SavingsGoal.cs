using System.ComponentModel.DataAnnotations;

namespace PersonalFinance.Web.Models
{
    public class SavingsGoal
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Goal name is required.")]
        [StringLength(100, MinimumLength = 2, ErrorMessage = "Goal name must be between 2 and 100 characters.")]
        public string Name { get; set; } = string.Empty;

        public decimal TargetAmount { get; set; }

        public decimal CurrentAmount { get; set; }

        public int AccountId { get; set; }
        public Account? Account { get; set; }

        public decimal ProgressPercentage => TargetAmount <= 0
            ? 0
            : Math.Min(100m, Math.Round((CurrentAmount / TargetAmount) * 100m, 1));

        public bool IsCompleted => CurrentAmount >= TargetAmount;
    }
}
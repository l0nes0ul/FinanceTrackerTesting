using System.ComponentModel.DataAnnotations;
using PersonalFinance.Web.Models.Enums;

namespace PersonalFinance.Web.Models
{
    public class Account
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Account name is required.")]
        [StringLength(100, MinimumLength = 2, ErrorMessage = "Account name must be between 2 and 100 characters.")]
        public string Name { get; set; } = string.Empty;

        public AccountType Type { get; set; }

        public decimal Balance { get; set; }

        public bool IsArchived { get; set; }

        public ICollection<Transaction> Transactions { get; set; } = new List<Transaction>();

        public ICollection<SavingsGoal> SavingsGoals { get; set; } = new List<SavingsGoal>();
    }
}
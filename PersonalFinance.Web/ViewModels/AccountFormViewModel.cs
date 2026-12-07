using System.ComponentModel.DataAnnotations;
using PersonalFinance.Web.Models.Enums;

namespace PersonalFinance.Web.ViewModels
{
    public class AccountFormViewModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Account name is required.")]
        [StringLength(100, MinimumLength = 2, ErrorMessage = "Account name must be between 2 and 100 characters.")]
        [Display(Name = "Account Name")]
        public string Name { get; set; } = string.Empty;

        [Required]
        [Display(Name = "Account Type")]
        public AccountType Type { get; set; } = AccountType.Card;

        [Display(Name = "Initial Balance")]
        public decimal Balance { get; set; }
    }
}
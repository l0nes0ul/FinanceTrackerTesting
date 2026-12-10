using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace PersonalFinance.Web.ViewModels
{
    public class SavingsGoalFormViewModel
    {
        [Required(ErrorMessage = "Goal name is required.")]
        [StringLength(100, MinimumLength = 2, ErrorMessage = "Goal name must be between 2 and 100 characters.")]
        [Display(Name = "Goal Name")]
        public string Name { get; set; } = string.Empty;

        [Display(Name = "Target Amount")]
        public decimal TargetAmount { get; set; }

        [Display(Name = "Initial Saved Amount")]
        public decimal CurrentAmount { get; set; }

        [Display(Name = "Linked Account")]
        public int AccountId { get; set; }

        public IEnumerable<SelectListItem> Accounts { get; set; } = Enumerable.Empty<SelectListItem>();
    }
}
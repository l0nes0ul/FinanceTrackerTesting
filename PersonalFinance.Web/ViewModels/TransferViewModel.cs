using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace PersonalFinance.Web.ViewModels
{
    public class TransferViewModel
    {
        [Required(ErrorMessage = "Please select a source account.")]
        [Display(Name = "From Account")]
        public int SourceAccountId { get; set; }

        [Required(ErrorMessage = "Please select a destination account.")]
        [Display(Name = "To Account")]
        public int DestinationAccountId { get; set; }

        [Required(ErrorMessage = "Transfer amount is required.")]
        [Display(Name = "Amount")]
        public decimal Amount { get; set; }

        public List<SelectListItem> AvailableAccounts { get; set; } = new();
    }
}
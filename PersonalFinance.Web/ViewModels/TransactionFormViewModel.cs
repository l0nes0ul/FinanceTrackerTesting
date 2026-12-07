using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace PersonalFinance.Web.ViewModels
{
    public class TransactionFormViewModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Please select an account.")]
        [Display(Name = "Account")]
        public int AccountId { get; set; }

        [Required(ErrorMessage = "Please select a category.")]
        [Display(Name = "Category")]
        public int CategoryId { get; set; }

        [Required(ErrorMessage = "Amount is required.")]
        [Display(Name = "Amount")]
        public decimal Amount { get; set; }

        [Required(ErrorMessage = "Date is required.")]
        [DataType(DataType.Date)]
        [Display(Name = "Date")]
        public DateTime Date { get; set; } = DateTime.Today;

        [StringLength(250, ErrorMessage = "Description cannot exceed 250 characters.")]
        [Display(Name = "Description")]
        public string? Description { get; set; }

        public List<SelectListItem> Accounts { get; set; } = new();
        public List<SelectListItem> Categories { get; set; } = new();
    }
}
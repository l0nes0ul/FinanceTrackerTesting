using System.ComponentModel.DataAnnotations;
using PersonalFinance.Web.Models.Enums;

namespace PersonalFinance.Web.ViewModels
{
    public class CategoryFormViewModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Category name is required.")]
        [StringLength(100, MinimumLength = 2, ErrorMessage = "Category name must be between 2 and 100 characters.")]
        [Display(Name = "Category Name")]
        public string Name { get; set; } = string.Empty;

        [Required]
        [Display(Name = "Category Type")]
        public CategoryType Type { get; set; } = CategoryType.Expense;

        [Display(Name = "Monthly Limit (optional)")]
        public decimal? MonthlyLimit { get; set; }
    }
}
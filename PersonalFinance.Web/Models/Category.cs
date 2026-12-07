using System.ComponentModel.DataAnnotations;
using PersonalFinance.Web.Models.Enums;

namespace PersonalFinance.Web.Models
{
    public class Category
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Category name is required.")]
        [StringLength(100, MinimumLength = 2, ErrorMessage = "Category name must be between 2 and 100 characters.")]
        public string Name { get; set; } = string.Empty;

        public CategoryType Type { get; set; }

        public decimal? MonthlyLimit { get; set; }

        public ICollection<Transaction> Transactions { get; set; } = new List<Transaction>();
    }
}
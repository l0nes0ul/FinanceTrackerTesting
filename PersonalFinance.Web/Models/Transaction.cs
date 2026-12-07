using System.ComponentModel.DataAnnotations;

namespace PersonalFinance.Web.Models
{
    public class Transaction
    {
        public int Id { get; set; }

        public int AccountId { get; set; }
        public Account? Account { get; set; }

        public int CategoryId { get; set; }
        public Category? Category { get; set; }

        public decimal Amount { get; set; }

        public DateTime Date { get; set; } = DateTime.Today;

        [StringLength(250, ErrorMessage = "Description cannot exceed 250 characters.")]
        public string? Description { get; set; }
    }
}
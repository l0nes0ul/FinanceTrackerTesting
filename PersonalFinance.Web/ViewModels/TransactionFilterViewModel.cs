using Microsoft.AspNetCore.Mvc.Rendering;
using PersonalFinance.Web.Models;
using PersonalFinance.Web.Models.Enums;

namespace PersonalFinance.Web.ViewModels
{
    public class TransactionFilterViewModel
    {
        public int? AccountId { get; set; }
        public int? CategoryId { get; set; }
        public CategoryType? Type { get; set; }
        public DateTime? DateFrom { get; set; }
        public DateTime? DateTo { get; set; }
        public string? SearchTerm { get; set; }

        public List<Transaction> Transactions { get; set; } = new();
        public List<SelectListItem> Accounts { get; set; } = new();
        public List<SelectListItem> Categories { get; set; } = new();

        public decimal FilteredIncome { get; set; }
        public decimal FilteredExpense { get; set; }
    }
}
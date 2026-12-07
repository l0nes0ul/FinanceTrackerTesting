using System.ComponentModel.DataAnnotations;

namespace PersonalFinance.Web.Models.Enums
{
    public enum CategoryType
    {
        [Display(Name = "Income")]
        Income = 0,

        [Display(Name = "Expense")]
        Expense = 1
    }
}
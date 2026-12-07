using System.ComponentModel.DataAnnotations;

namespace PersonalFinance.Web.Models.Enums
{
    public enum AccountType
    {
        [Display(Name = "Cash")]
        Cash = 0,

        [Display(Name = "Bank Card")]
        Card = 1,

        [Display(Name = "Savings")]
        Savings = 2
    }
}
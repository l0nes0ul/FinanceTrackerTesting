using PersonalFinance.Web.Services.Models;

namespace PersonalFinance.Web.Services.Interfaces
{
    public interface IDashboardService
    {
        Task<DashboardSummary> GetSummaryAsync(int year, int month);
    }
}
using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using PersonalFinance.Web.Models;
using PersonalFinance.Web.Services.Interfaces;

namespace PersonalFinance.Web.Controllers
{
    public class HomeController : Controller
    {
        private readonly IDashboardService _dashboardService;

        public HomeController(IDashboardService dashboardService)
        {
            _dashboardService = dashboardService;
        }

        public async Task<IActionResult> Index(int? year = null, int? month = null)
        {
            var today = DateTime.Today;
            var targetYear = year is >= 2000 and <= 2100 ? year.Value : today.Year;
            var targetMonth = month is >= 1 and <= 12 ? month.Value : today.Month;

            var summary = await _dashboardService.GetSummaryAsync(targetYear, targetMonth);
            return View(summary);
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
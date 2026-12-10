using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using PersonalFinance.Web.Models;
using PersonalFinance.Web.Services.Exceptions;
using PersonalFinance.Web.Services.Interfaces;
using PersonalFinance.Web.ViewModels;

namespace PersonalFinance.Web.Controllers
{
    public class SavingsGoalsController : Controller
    {
        private readonly ISavingsGoalService _goalService;
        private readonly IAccountService _accountService;

        public SavingsGoalsController(
            ISavingsGoalService goalService,
            IAccountService accountService)
        {
            _goalService = goalService;
            _accountService = accountService;
        }

        public async Task<IActionResult> Index()
        {
            var goals = await _goalService.GetAllAsync();
            return View(goals);
        }

        public async Task<IActionResult> Create()
        {
            var model = new SavingsGoalFormViewModel
            {
                Accounts = await GetActiveAccountSelectListAsync()
            };
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(SavingsGoalFormViewModel model)
        {
            if (!ModelState.IsValid)
            {
                model.Accounts = await GetActiveAccountSelectListAsync();
                return View(model);
            }

            try
            {
                var goal = new SavingsGoal
                {
                    Name = model.Name,
                    TargetAmount = model.TargetAmount,
                    CurrentAmount = model.CurrentAmount,
                    AccountId = model.AccountId
                };

                await _goalService.CreateAsync(goal);
                TempData["SuccessMessage"] = $"Savings goal '{goal.Name}' was created successfully.";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex) when (ex is BusinessRuleException or KeyNotFoundException)
            {
                ModelState.AddModelError(string.Empty, ex.Message);
                model.Accounts = await GetActiveAccountSelectListAsync();
                return View(model);
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Contribute(int id, decimal amount)
        {
            try
            {
                await _goalService.ContributeAsync(id, amount);
                TempData["SuccessMessage"] = $"Added {amount:C2} to your savings goal.";
            }
            catch (Exception ex) when (ex is BusinessRuleException or KeyNotFoundException)
            {
                TempData["ErrorMessage"] = ex.Message;
            }

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            try
            {
                await _goalService.DeleteAsync(id);
                TempData["SuccessMessage"] = "Savings goal was deleted successfully.";
            }
            catch (Exception ex) when (ex is BusinessRuleException or KeyNotFoundException)
            {
                TempData["ErrorMessage"] = ex.Message;
            }

            return RedirectToAction(nameof(Index));
        }

        private async Task<IEnumerable<SelectListItem>> GetActiveAccountSelectListAsync()
        {
            var accounts = await _accountService.GetAllAsync(includeArchived: false);
            return accounts.Select(a => new SelectListItem
                {
                    Value = a.Id.ToString(),
                    Text = $"{a.Name} ({a.Balance:C2})"
                });
        }
    }
}
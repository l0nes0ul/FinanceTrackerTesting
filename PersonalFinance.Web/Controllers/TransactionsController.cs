using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using PersonalFinance.Web.Models;
using PersonalFinance.Web.Models.Enums;
using PersonalFinance.Web.Services.Exceptions;
using PersonalFinance.Web.Services.Interfaces;
using PersonalFinance.Web.ViewModels;

namespace PersonalFinance.Web.Controllers
{
    public class TransactionsController : Controller
    {
        private readonly ITransactionService _transactionService;
        private readonly IAccountService _accountService;
        private readonly ICategoryService _categoryService;

        public TransactionsController(
            ITransactionService transactionService,
            IAccountService accountService,
            ICategoryService categoryService)
        {
            _transactionService = transactionService;
            _accountService = accountService;
            _categoryService = categoryService;
        }

        public async Task<IActionResult> Index(
            int? accountId = null,
            int? categoryId = null,
            CategoryType? type = null,
            DateTime? dateFrom = null,
            DateTime? dateTo = null,
            string? searchTerm = null)
        {
            var transactions = (await _transactionService.GetFilteredAsync(
                accountId, categoryId, type, dateFrom, dateTo, searchTerm)).ToList();

            var accounts = await _accountService.GetAllAsync(includeArchived: true);
            var categories = await _categoryService.GetAllAsync();

            var model = new TransactionFilterViewModel
            {
                AccountId = accountId,
                CategoryId = categoryId,
                Type = type,
                DateFrom = dateFrom,
                DateTo = dateTo,
                SearchTerm = searchTerm,
                Transactions = transactions,
                Accounts = accounts.Select(a => new SelectListItem
                {
                    Value = a.Id.ToString(),
                    Text = a.IsArchived ? $"{a.Name} (Archived)" : a.Name,
                    Selected = a.Id == accountId
                }).ToList(),
                Categories = categories.Select(c => new SelectListItem
                {
                    Value = c.Id.ToString(),
                    Text = $"{c.Name} ({c.Type})",
                    Selected = c.Id == categoryId
                }).ToList(),
                FilteredIncome = transactions
                    .Where(t => t.Category?.Type == CategoryType.Income)
                    .Sum(t => t.Amount),
                FilteredExpense = transactions
                    .Where(t => t.Category?.Type == CategoryType.Expense)
                    .Sum(t => t.Amount)
            };

            return View(model);
        }

        public async Task<IActionResult> Create()
        {
            var model = new TransactionFormViewModel
            {
                Date = DateTime.Today
            };

            await PopulateFormDropdownsAsync(model, includeArchivedAccountId: null);
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(TransactionFormViewModel model)
        {
            if (!ModelState.IsValid)
            {
                await PopulateFormDropdownsAsync(model, includeArchivedAccountId: null);
                return View(model);
            }

            try
            {
                var transaction = new Transaction
                {
                    AccountId = model.AccountId,
                    CategoryId = model.CategoryId,
                    Amount = model.Amount,
                    Date = model.Date,
                    Description = model.Description
                };

                var result = await _transactionService.CreateAsync(transaction);
                TempData["SuccessMessage"] = "Transaction was recorded successfully.";

                if (result.BudgetLimitExceeded && !string.IsNullOrWhiteSpace(result.BudgetWarningMessage))
                {
                    TempData["WarningMessage"] = result.BudgetWarningMessage;
                }

                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex) when (ex is BusinessRuleException or KeyNotFoundException)
            {
                ModelState.AddModelError(string.Empty, ex.Message);
                await PopulateFormDropdownsAsync(model, includeArchivedAccountId: null);
                return View(model);
            }
        }

        public async Task<IActionResult> Edit(int id)
        {
            var transaction = await _transactionService.GetByIdAsync(id);
            if (transaction is null)
            {
                return NotFound();
            }

            var model = new TransactionFormViewModel
            {
                Id = transaction.Id,
                AccountId = transaction.AccountId,
                CategoryId = transaction.CategoryId,
                Amount = transaction.Amount,
                Date = transaction.Date,
                Description = transaction.Description
            };

            await PopulateFormDropdownsAsync(model, includeArchivedAccountId: transaction.AccountId);
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(TransactionFormViewModel model)
        {
            if (!ModelState.IsValid)
            {
                await PopulateFormDropdownsAsync(model, includeArchivedAccountId: model.AccountId);
                return View(model);
            }

            try
            {
                var transaction = new Transaction
                {
                    Id = model.Id,
                    AccountId = model.AccountId,
                    CategoryId = model.CategoryId,
                    Amount = model.Amount,
                    Date = model.Date,
                    Description = model.Description
                };

                var result = await _transactionService.UpdateAsync(transaction);
                TempData["SuccessMessage"] = "Transaction was updated successfully.";

                if (result.BudgetLimitExceeded && !string.IsNullOrWhiteSpace(result.BudgetWarningMessage))
                {
                    TempData["WarningMessage"] = result.BudgetWarningMessage;
                }

                return RedirectToAction(nameof(Index));
            }
            catch (KeyNotFoundException)
            {
                return NotFound();
            }
            catch (BusinessRuleException ex)
            {
                ModelState.AddModelError(string.Empty, ex.Message);
                await PopulateFormDropdownsAsync(model, includeArchivedAccountId: model.AccountId);
                return View(model);
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            try
            {
                await _transactionService.DeleteAsync(id);
                TempData["SuccessMessage"] = "Transaction was deleted successfully.";
            }
            catch (Exception ex) when (ex is BusinessRuleException or KeyNotFoundException)
            {
                TempData["ErrorMessage"] = ex.Message;
            }

            return RedirectToAction(nameof(Index));
        }

        private async Task PopulateFormDropdownsAsync(TransactionFormViewModel model, int? includeArchivedAccountId)
        {
            var allAccounts = await _accountService.GetAllAsync(includeArchived: true);
            var categories = await _categoryService.GetAllAsync();

            model.Accounts = allAccounts
                .Where(a => !a.IsArchived || a.Id == includeArchivedAccountId)
                .Select(a => new SelectListItem
                {
                    Value = a.Id.ToString(),
                    Text = a.IsArchived
                        ? $"{a.Name} (Archived - {a.Balance:C2})"
                        : $"{a.Name} ({a.Balance:C2})"
                })
                .ToList();

            model.Categories = categories
                .Select(c => new SelectListItem
                {
                    Value = c.Id.ToString(),
                    Text = $"{c.Name} ({c.Type})"
                })
                .ToList();
        }
    }
}
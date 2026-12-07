using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using PersonalFinance.Web.Models;
using PersonalFinance.Web.Services.Exceptions;
using PersonalFinance.Web.Services.Interfaces;
using PersonalFinance.Web.ViewModels;

namespace PersonalFinance.Web.Controllers
{
    public class AccountsController : Controller
    {
        private readonly IAccountService _accountService;

        public AccountsController(IAccountService accountService)
        {
            _accountService = accountService;
        }

        public async Task<IActionResult> Index()
        {
            var accounts = await _accountService.GetAllAsync(includeArchived: true);
            return View(accounts);
        }

        public IActionResult Create()
        {
            return View(new AccountFormViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(AccountFormViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            try
            {
                var account = new Account
                {
                    Name = model.Name,
                    Type = model.Type,
                    Balance = model.Balance
                };

                await _accountService.CreateAsync(account);
                TempData["SuccessMessage"] = $"Account '{account.Name}' was created successfully.";
                return RedirectToAction(nameof(Index));
            }
            catch (BusinessRuleException ex)
            {
                ModelState.AddModelError(string.Empty, ex.Message);
                return View(model);
            }
        }

        public async Task<IActionResult> Edit(int id)
        {
            var account = await _accountService.GetByIdAsync(id);
            if (account is null)
            {
                return NotFound();
            }

            var model = new AccountFormViewModel
            {
                Id = account.Id,
                Name = account.Name,
                Type = account.Type,
                Balance = account.Balance
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(AccountFormViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            try
            {
                var account = new Account
                {
                    Id = model.Id,
                    Name = model.Name,
                    Type = model.Type
                };

                await _accountService.UpdateAsync(account);
                TempData["SuccessMessage"] = $"Account '{model.Name.Trim()}' was updated successfully.";
                return RedirectToAction(nameof(Index));
            }
            catch (KeyNotFoundException)
            {
                return NotFound();
            }
            catch (BusinessRuleException ex)
            {
                ModelState.AddModelError(string.Empty, ex.Message);
                return View(model);
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleArchive(int id)
        {
            try
            {
                await _accountService.ToggleArchiveAsync(id);
                TempData["SuccessMessage"] = "Account archive status was updated.";
            }
            catch (KeyNotFoundException ex)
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
                await _accountService.DeleteAsync(id);
                TempData["SuccessMessage"] = "Account was deleted successfully.";
            }
            catch (Exception ex) when (ex is BusinessRuleException or KeyNotFoundException)
            {
                TempData["ErrorMessage"] = ex.Message;
            }

            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> Transfer()
        {
            var model = new TransferViewModel
            {
                AvailableAccounts = await BuildActiveAccountSelectListAsync()
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Transfer(TransferViewModel model)
        {
            if (!ModelState.IsValid)
            {
                model.AvailableAccounts = await BuildActiveAccountSelectListAsync();
                return View(model);
            }

            try
            {
                await _accountService.TransferAsync(model.SourceAccountId, model.DestinationAccountId, model.Amount);
                TempData["SuccessMessage"] = $"Transferred {model.Amount:C2} successfully.";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex) when (ex is BusinessRuleException or KeyNotFoundException)
            {
                ModelState.AddModelError(string.Empty, ex.Message);
                model.AvailableAccounts = await BuildActiveAccountSelectListAsync();
                return View(model);
            }
        }

        private async Task<List<SelectListItem>> BuildActiveAccountSelectListAsync()
        {
            var activeAccounts = await _accountService.GetAllAsync(includeArchived: false);
            return activeAccounts
                .Select(a => new SelectListItem
                {
                    Value = a.Id.ToString(),
                    Text = $"{a.Name} ({a.Balance:C2})"
                })
                .ToList();
        }
    }
}
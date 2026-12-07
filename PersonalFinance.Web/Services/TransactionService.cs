using System.Globalization;
using PersonalFinance.Web.Models;
using PersonalFinance.Web.Models.Enums;
using PersonalFinance.Web.Repositories.Interfaces;
using PersonalFinance.Web.Services.Exceptions;
using PersonalFinance.Web.Services.Interfaces;
using PersonalFinance.Web.Services.Models;

namespace PersonalFinance.Web.Services
{
    public class TransactionService : ITransactionService
    {
        private readonly ITransactionRepository _transactionRepository;
        private readonly IAccountRepository _accountRepository;
        private readonly ICategoryRepository _categoryRepository;

        public TransactionService(
            ITransactionRepository transactionRepository,
            IAccountRepository accountRepository,
            ICategoryRepository categoryRepository)
        {
            _transactionRepository = transactionRepository;
            _accountRepository = accountRepository;
            _categoryRepository = categoryRepository;
        }

        public Task<IEnumerable<Transaction>> GetFilteredAsync(
            int? accountId = null,
            int? categoryId = null,
            CategoryType? type = null,
            DateTime? dateFrom = null,
            DateTime? dateTo = null,
            string? searchTerm = null)
        {
            return _transactionRepository.GetFilteredAsync(
                accountId, categoryId, type, dateFrom, dateTo, searchTerm);
        }

        public Task<Transaction?> GetByIdAsync(int id)
        {
            return _transactionRepository.GetByIdAsync(id);
        }

        public async Task<TransactionOperationResult> CreateAsync(Transaction transaction)
        {
            ArgumentNullException.ThrowIfNull(transaction);
            ValidateTransactionInput(transaction);

            var account = await _accountRepository.GetByIdAsync(transaction.AccountId)
                ?? throw new KeyNotFoundException($"Account with ID {transaction.AccountId} was not found.");

            if (account.IsArchived)
            {
                throw new BusinessRuleException("Cannot add transactions to an archived account.");
            }

            var category = await _categoryRepository.GetByIdAsync(transaction.CategoryId)
                ?? throw new KeyNotFoundException($"Category with ID {transaction.CategoryId} was not found.");

            var newBalance = ApplyTransactionEffect(account.Balance, category.Type, transaction.Amount);
            if (newBalance < 0)
            {
                throw new BusinessRuleException("Insufficient funds in the selected account.");
            }

            var (limitExceeded, warningMessage) = await CheckBudgetLimitAsync(
                category,
                transaction.Date,
                transaction.Amount,
                excludeTransactionId: null);

            transaction.Description = string.IsNullOrWhiteSpace(transaction.Description)
                ? null
                : transaction.Description.Trim();
            transaction.Date = transaction.Date.Date;

            account.Balance = newBalance;

            await _transactionRepository.AddAsync(transaction);
            await _accountRepository.UpdateAsync(account);

            return new TransactionOperationResult
            {
                Transaction = transaction,
                BudgetLimitExceeded = limitExceeded,
                BudgetWarningMessage = warningMessage
            };
        }

        public async Task<TransactionOperationResult> UpdateAsync(Transaction transaction)
        {
            ArgumentNullException.ThrowIfNull(transaction);
            ValidateTransactionInput(transaction);

            var existing = await _transactionRepository.GetByIdAsync(transaction.Id)
                ?? throw new KeyNotFoundException($"Transaction with ID {transaction.Id} was not found.");

            var oldAccount = await _accountRepository.GetByIdAsync(existing.AccountId)
                ?? throw new KeyNotFoundException($"Account with ID {existing.AccountId} was not found.");

            var oldCategory = await _categoryRepository.GetByIdAsync(existing.CategoryId)
                ?? throw new KeyNotFoundException($"Category with ID {existing.CategoryId} was not found.");

            var isSameAccount = existing.AccountId == transaction.AccountId;
            var newAccount = isSameAccount
                ? oldAccount
                : await _accountRepository.GetByIdAsync(transaction.AccountId)
                    ?? throw new KeyNotFoundException($"Account with ID {transaction.AccountId} was not found.");

            if (oldAccount.IsArchived || newAccount.IsArchived)
            {
                throw new BusinessRuleException("Cannot modify transactions involving archived accounts.");
            }

            var newCategory = existing.CategoryId == transaction.CategoryId
                ? oldCategory
                : await _categoryRepository.GetByIdAsync(transaction.CategoryId)
                    ?? throw new KeyNotFoundException($"Category with ID {transaction.CategoryId} was not found.");

            if (isSameAccount)
            {
                var revertedBalance = RevertTransactionEffect(oldAccount.Balance, oldCategory.Type, existing.Amount);
                var updatedBalance = ApplyTransactionEffect(revertedBalance, newCategory.Type, transaction.Amount);

                if (updatedBalance < 0)
                {
                    throw new BusinessRuleException("Insufficient funds in the selected account.");
                }

                oldAccount.Balance = updatedBalance;
            }
            else
            {
                var oldAccountUpdatedBalance = RevertTransactionEffect(oldAccount.Balance, oldCategory.Type, existing.Amount);
                if (oldAccountUpdatedBalance < 0)
                {
                    throw new BusinessRuleException(
                        "Cannot move this transaction because the original account balance would become negative.");
                }

                var newAccountUpdatedBalance = ApplyTransactionEffect(newAccount.Balance, newCategory.Type, transaction.Amount);
                if (newAccountUpdatedBalance < 0)
                {
                    throw new BusinessRuleException("Insufficient funds in the target account.");
                }

                oldAccount.Balance = oldAccountUpdatedBalance;
                newAccount.Balance = newAccountUpdatedBalance;
            }

            var (limitExceeded, warningMessage) = await CheckBudgetLimitAsync(
                newCategory,
                transaction.Date,
                transaction.Amount,
                excludeTransactionId: existing.Id);

            existing.AccountId = transaction.AccountId;
            existing.CategoryId = transaction.CategoryId;
            existing.Amount = transaction.Amount;
            existing.Date = transaction.Date.Date;
            existing.Description = string.IsNullOrWhiteSpace(transaction.Description)
                ? null
                : transaction.Description.Trim();

            await _transactionRepository.UpdateAsync(existing);
            await _accountRepository.UpdateAsync(oldAccount);

            if (!isSameAccount)
            {
                await _accountRepository.UpdateAsync(newAccount);
            }

            return new TransactionOperationResult
            {
                Transaction = existing,
                BudgetLimitExceeded = limitExceeded,
                BudgetWarningMessage = warningMessage
            };
        }

        public async Task DeleteAsync(int id)
        {
            var existing = await _transactionRepository.GetByIdAsync(id)
                ?? throw new KeyNotFoundException($"Transaction with ID {id} was not found.");

            var account = await _accountRepository.GetByIdAsync(existing.AccountId)
                ?? throw new KeyNotFoundException($"Account with ID {existing.AccountId} was not found.");

            if (account.IsArchived)
            {
                throw new BusinessRuleException("Cannot delete transactions from an archived account.");
            }

            var category = await _categoryRepository.GetByIdAsync(existing.CategoryId)
                ?? throw new KeyNotFoundException($"Category with ID {existing.CategoryId} was not found.");

            var revertedBalance = RevertTransactionEffect(account.Balance, category.Type, existing.Amount);
            if (revertedBalance < 0)
            {
                throw new BusinessRuleException(
                    "Cannot delete this income transaction because the account balance would become negative.");
            }

            account.Balance = revertedBalance;

            await _transactionRepository.DeleteAsync(existing);
            await _accountRepository.UpdateAsync(account);
        }

        private static void ValidateTransactionInput(Transaction transaction)
        {
            if (transaction.Amount <= 0)
            {
                throw new BusinessRuleException("Transaction amount must be greater than zero.");
            }

            if (transaction.Date.Date > DateTime.Today)
            {
                throw new BusinessRuleException("Transaction date cannot be in the future.");
            }
        }

        private static decimal ApplyTransactionEffect(decimal currentBalance, CategoryType type, decimal amount)
        {
            return type == CategoryType.Income
                ? currentBalance + amount
                : currentBalance - amount;
        }

        private static decimal RevertTransactionEffect(decimal currentBalance, CategoryType type, decimal amount)
        {
            return type == CategoryType.Income
                ? currentBalance - amount
                : currentBalance + amount;
        }

        private async Task<(bool Exceeded, string? Message)> CheckBudgetLimitAsync(
            Category category,
            DateTime date,
            decimal newAmount,
            int? excludeTransactionId)
        {
            if (category.Type != CategoryType.Expense || !category.MonthlyLimit.HasValue)
            {
                return (false, null);
            }

            var existingMonthlySpent = await _transactionRepository.GetMonthlySpentByCategoryAsync(
                category.Id,
                date.Year,
                date.Month,
                excludeTransactionId);

            var totalMonthlySpent = existingMonthlySpent + newAmount;

            if (totalMonthlySpent <= category.MonthlyLimit.Value)
            {
                return (false, null);
            }

            var culture = CultureInfo.InvariantCulture;
            var warning =
                $"Monthly budget limit for '{category.Name}' exceeded: " +
                $"{totalMonthlySpent.ToString("F2", culture)} / {category.MonthlyLimit.Value.ToString("F2", culture)}.";

            return (true, warning);
        }
    }
}
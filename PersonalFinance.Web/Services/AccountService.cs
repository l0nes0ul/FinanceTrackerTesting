using PersonalFinance.Web.Models;
using PersonalFinance.Web.Repositories.Interfaces;
using PersonalFinance.Web.Services.Exceptions;
using PersonalFinance.Web.Services.Interfaces;

namespace PersonalFinance.Web.Services
{
    public class AccountService : IAccountService
    {
        private readonly IAccountRepository _accountRepository;

        public AccountService(IAccountRepository accountRepository)
        {
            _accountRepository = accountRepository;
        }

        public Task<IEnumerable<Account>> GetAllAsync(bool includeArchived = true)
        {
            return _accountRepository.GetAllAsync(includeArchived);
        }

        public Task<Account?> GetByIdAsync(int id)
        {
            return _accountRepository.GetByIdAsync(id);
        }

        public async Task<Account> CreateAsync(Account account)
        {
            ArgumentNullException.ThrowIfNull(account);

            var normalizedName = account.Name?.Trim() ?? string.Empty;
            if (string.IsNullOrWhiteSpace(normalizedName))
            {
                throw new BusinessRuleException("Account name cannot be empty.");
            }

            if (account.Balance < 0)
            {
                throw new BusinessRuleException("Initial account balance cannot be negative.");
            }

            if (await _accountRepository.ExistsByNameAsync(normalizedName))
            {
                throw new BusinessRuleException($"An account named '{normalizedName}' already exists.");
            }

            account.Name = normalizedName;
            account.IsArchived = false;

            await _accountRepository.AddAsync(account);
            return account;
        }

        public async Task UpdateAsync(Account account)
        {
            ArgumentNullException.ThrowIfNull(account);

            var existing = await _accountRepository.GetByIdAsync(account.Id)
                ?? throw new KeyNotFoundException($"Account with ID {account.Id} was not found.");

            var normalizedName = account.Name?.Trim() ?? string.Empty;
            if (string.IsNullOrWhiteSpace(normalizedName))
            {
                throw new BusinessRuleException("Account name cannot be empty.");
            }

            if (await _accountRepository.ExistsByNameAsync(normalizedName, existing.Id))
            {
                throw new BusinessRuleException($"An account named '{normalizedName}' already exists.");
            }

            existing.Name = normalizedName;
            existing.Type = account.Type;

            await _accountRepository.UpdateAsync(existing);
        }

        public async Task ToggleArchiveAsync(int id)
        {
            var existing = await _accountRepository.GetByIdAsync(id)
                ?? throw new KeyNotFoundException($"Account with ID {id} was not found.");

            existing.IsArchived = !existing.IsArchived;
            await _accountRepository.UpdateAsync(existing);
        }

        public async Task DeleteAsync(int id)
        {
            var existing = await _accountRepository.GetByIdAsync(id)
                ?? throw new KeyNotFoundException($"Account with ID {id} was not found.");

            if (await _accountRepository.HasTransactionsAsync(id))
            {
                throw new BusinessRuleException(
                    "Cannot delete an account that has linked transactions. Archive it instead.");
            }

            await _accountRepository.DeleteAsync(existing);
        }

        public async Task TransferAsync(int sourceAccountId, int destinationAccountId, decimal amount)
        {
            if (amount <= 0)
            {
                throw new BusinessRuleException("Transfer amount must be greater than zero.");
            }

            if (sourceAccountId == destinationAccountId)
            {
                throw new BusinessRuleException("Source and destination accounts must be different.");
            }

            var sourceAccount = await _accountRepository.GetByIdAsync(sourceAccountId)
                ?? throw new KeyNotFoundException($"Source account with ID {sourceAccountId} was not found.");

            var destinationAccount = await _accountRepository.GetByIdAsync(destinationAccountId)
                ?? throw new KeyNotFoundException($"Destination account with ID {destinationAccountId} was not found.");

            if (sourceAccount.IsArchived || destinationAccount.IsArchived)
            {
                throw new BusinessRuleException("Cannot perform transfers involving archived accounts.");
            }

            if (sourceAccount.Balance < amount)
            {
                throw new BusinessRuleException("Insufficient funds in the source account.");
            }

            sourceAccount.Balance -= amount;
            destinationAccount.Balance += amount;

            await _accountRepository.UpdateAsync(sourceAccount);
            await _accountRepository.UpdateAsync(destinationAccount);
        }
    }
}
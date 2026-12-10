using PersonalFinance.Web.Models;
using PersonalFinance.Web.Repositories.Interfaces;
using PersonalFinance.Web.Services.Exceptions;
using PersonalFinance.Web.Services.Interfaces;

namespace PersonalFinance.Web.Services
{
    public class SavingsGoalService : ISavingsGoalService
    {
        private readonly ISavingsGoalRepository _goalRepository;
        private readonly IAccountRepository _accountRepository;

        public SavingsGoalService(
            ISavingsGoalRepository goalRepository,
            IAccountRepository accountRepository)
        {
            _goalRepository = goalRepository;
            _accountRepository = accountRepository;
        }

        public Task<IEnumerable<SavingsGoal>> GetAllAsync()
        {
            return _goalRepository.GetAllAsync();
        }

        public Task<SavingsGoal?> GetByIdAsync(int id)
        {
            return _goalRepository.GetByIdAsync(id);
        }

        public async Task<SavingsGoal> CreateAsync(SavingsGoal goal)
        {
            ArgumentNullException.ThrowIfNull(goal);

            var normalizedName = goal.Name?.Trim() ?? string.Empty;
            if (string.IsNullOrWhiteSpace(normalizedName))
            {
                throw new BusinessRuleException("Goal name cannot be empty.");
            }

            if (goal.TargetAmount <= 0)
            {
                throw new BusinessRuleException("Target amount must be greater than zero.");
            }

            if (goal.CurrentAmount < 0)
            {
                throw new BusinessRuleException("Initial saved amount cannot be negative.");
            }

            if (goal.CurrentAmount > goal.TargetAmount)
            {
                throw new BusinessRuleException("Initial saved amount cannot exceed the target amount.");
            }

            if (await _goalRepository.ExistsByNameAsync(normalizedName))
            {
                throw new BusinessRuleException($"A savings goal named '{normalizedName}' already exists.");
            }

            var account = await _accountRepository.GetByIdAsync(goal.AccountId)
                ?? throw new KeyNotFoundException($"Account with ID {goal.AccountId} was not found.");

            if (account.IsArchived)
            {
                throw new BusinessRuleException("Cannot link a savings goal to an archived account.");
            }

            goal.Name = normalizedName;
            await _goalRepository.AddAsync(goal);
            return goal;
        }

        public async Task ContributeAsync(int goalId, decimal amount)
        {
            if (amount <= 0)
            {
                throw new BusinessRuleException("Contribution amount must be greater than zero.");
            }

            var goal = await _goalRepository.GetByIdAsync(goalId)
                ?? throw new KeyNotFoundException($"Savings goal with ID {goalId} was not found.");

            var account = await _accountRepository.GetByIdAsync(goal.AccountId)
                ?? throw new KeyNotFoundException($"Account with ID {goal.AccountId} was not found.");

            if (account.IsArchived)
            {
                throw new BusinessRuleException("Cannot transfer funds from an archived account.");
            }

            if (account.Balance < amount)
            {
                throw new BusinessRuleException("Insufficient funds on the linked account.");
            }

            var remainingAmount = goal.TargetAmount - goal.CurrentAmount;
            if (remainingAmount <= 0)
            {
                throw new BusinessRuleException("This savings goal is already completed.");
            }

            if (amount > remainingAmount)
            {
                throw new BusinessRuleException($"Contribution cannot exceed the remaining target amount ({remainingAmount:C2}).");
            }

            account.Balance -= amount;
            goal.CurrentAmount += amount;

            await _accountRepository.UpdateAsync(account);
            await _goalRepository.UpdateAsync(goal);
        }

        public async Task DeleteAsync(int id)
        {
            var existing = await _goalRepository.GetByIdAsync(id)
                ?? throw new KeyNotFoundException($"Savings goal with ID {id} was not found.");

            await _goalRepository.DeleteAsync(existing);
        }
    }
}
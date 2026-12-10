using PersonalFinance.Web.Models;

namespace PersonalFinance.Web.Repositories.Interfaces
{
    public interface ISavingsGoalRepository
    {
        Task<IEnumerable<SavingsGoal>> GetAllAsync();
        Task<SavingsGoal?> GetByIdAsync(int id);
        Task<bool> ExistsByNameAsync(string name, int? excludeId = null);
        Task AddAsync(SavingsGoal goal);
        Task UpdateAsync(SavingsGoal goal);
        Task DeleteAsync(SavingsGoal goal);
    }
}
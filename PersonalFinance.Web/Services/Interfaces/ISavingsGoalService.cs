using PersonalFinance.Web.Models;

namespace PersonalFinance.Web.Services.Interfaces
{
    public interface ISavingsGoalService
    {
        Task<IEnumerable<SavingsGoal>> GetAllAsync();
        Task<SavingsGoal?> GetByIdAsync(int id);
        Task<SavingsGoal> CreateAsync(SavingsGoal goal);
        Task ContributeAsync(int goalId, decimal amount);
        Task DeleteAsync(int id);
    }
}
using Microsoft.EntityFrameworkCore;
using PersonalFinance.Web.Data;
using PersonalFinance.Web.Models;
using PersonalFinance.Web.Repositories.Interfaces;

namespace PersonalFinance.Web.Repositories
{
    public class SavingsGoalRepository : ISavingsGoalRepository
    {
        private readonly AppDbContext _context;

        public SavingsGoalRepository(AppDbContext context)
        {
            _context = context;
        }

        public async Task<IEnumerable<SavingsGoal>> GetAllAsync()
        {
            return await _context.SavingsGoals
                .Include(g => g.Account)
                .OrderBy(g => g.CurrentAmount >= g.TargetAmount)
                .ThenBy(g => g.Name)
                .ToListAsync();
        }

        public async Task<SavingsGoal?> GetByIdAsync(int id)
        {
            return await _context.SavingsGoals
                .Include(g => g.Account)
                .FirstOrDefaultAsync(g => g.Id == id);
        }

        public async Task<bool> ExistsByNameAsync(string name, int? excludeId = null)
        {
            var normalized = name.Trim().ToLower();
            return await _context.SavingsGoals.AnyAsync(g =>
                g.Name.ToLower() == normalized &&
                (!excludeId.HasValue || g.Id != excludeId.Value));
        }

        public async Task AddAsync(SavingsGoal goal)
        {
            _context.SavingsGoals.Add(goal);
            await _context.SaveChangesAsync();
        }

        public async Task UpdateAsync(SavingsGoal goal)
        {
            _context.SavingsGoals.Update(goal);
            await _context.SaveChangesAsync();
        }

        public async Task DeleteAsync(SavingsGoal goal)
        {
            _context.SavingsGoals.Remove(goal);
            await _context.SaveChangesAsync();
        }
    }
}
using Microsoft.EntityFrameworkCore;
using PersonalFinance.Web.Data;
using PersonalFinance.Web.Models;
using PersonalFinance.Web.Repositories.Interfaces;

namespace PersonalFinance.Web.Repositories
{
    public class AccountRepository : IAccountRepository
    {
        private readonly AppDbContext _context;

        public AccountRepository(AppDbContext context)
        {
            _context = context;
        }

        public async Task<IEnumerable<Account>> GetAllAsync(bool includeArchived = true)
        {
            var query = _context.Accounts.AsQueryable();

            if (!includeArchived)
            {
                query = query.Where(a => !a.IsArchived);
            }

            return await query
                .OrderBy(a => a.IsArchived)
                .ThenBy(a => a.Name)
                .ToListAsync();
        }

        public async Task<Account?> GetByIdAsync(int id)
        {
            return await _context.Accounts.FirstOrDefaultAsync(a => a.Id == id);
        }

        public async Task<bool> ExistsByNameAsync(string name, int? excludeId = null)
        {
            var normalized = name.Trim().ToLower();
            return await _context.Accounts.AnyAsync(a =>
                a.Name.ToLower() == normalized &&
                (!excludeId.HasValue || a.Id != excludeId.Value));
        }

        public async Task<bool> HasTransactionsAsync(int accountId)
        {
            return await _context.Transactions.AnyAsync(t => t.AccountId == accountId);
        }

        public async Task AddAsync(Account account)
        {
            _context.Accounts.Add(account);
            await _context.SaveChangesAsync();
        }

        public async Task UpdateAsync(Account account)
        {
            _context.Accounts.Update(account);
            await _context.SaveChangesAsync();
        }

        public async Task DeleteAsync(Account account)
        {
            _context.Accounts.Remove(account);
            await _context.SaveChangesAsync();
        }
    }
}
using PersonalFinance.Web.Models;

namespace PersonalFinance.Web.Services.Interfaces
{
    public interface IAccountService
    {
        Task<IEnumerable<Account>> GetAllAsync(bool includeArchived = true);
        Task<Account?> GetByIdAsync(int id);
        Task<Account> CreateAsync(Account account);
        Task UpdateAsync(Account account);
        Task ToggleArchiveAsync(int id);
        Task DeleteAsync(int id);
        Task TransferAsync(int sourceAccountId, int destinationAccountId, decimal amount);
    }
}
using PersonalFinance.Web.Models;
using PersonalFinance.Web.Models.Enums;

namespace PersonalFinance.Web.Repositories.Interfaces
{
    public interface ITransactionRepository
    {
        Task<IEnumerable<Transaction>> GetFilteredAsync(
            int? accountId = null,
            int? categoryId = null,
            CategoryType? type = null,
            DateTime? dateFrom = null,
            DateTime? dateTo = null,
            string? searchTerm = null);

        Task<IEnumerable<Transaction>> GetByMonthAsync(int year, int month);
        Task<IEnumerable<Transaction>> GetRecentAsync(int count);
        Task<Transaction?> GetByIdAsync(int id);
        Task<decimal> GetMonthlySpentByCategoryAsync(int categoryId, int year, int month, int? excludeTransactionId = null);
        Task AddAsync(Transaction transaction);
        Task UpdateAsync(Transaction transaction);
        Task DeleteAsync(Transaction transaction);
    }
}
using PersonalFinance.Web.Models;
using PersonalFinance.Web.Models.Enums;
using PersonalFinance.Web.Services.Models;

namespace PersonalFinance.Web.Services.Interfaces
{
    public interface ITransactionService
    {
        Task<IEnumerable<Transaction>> GetFilteredAsync(
            int? accountId = null,
            int? categoryId = null,
            CategoryType? type = null,
            DateTime? dateFrom = null,
            DateTime? dateTo = null,
            string? searchTerm = null);

        Task<Transaction?> GetByIdAsync(int id);
        Task<TransactionOperationResult> CreateAsync(Transaction transaction);
        Task<TransactionOperationResult> UpdateAsync(Transaction transaction);
        Task DeleteAsync(int id);
    }
}
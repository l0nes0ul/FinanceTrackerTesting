using PersonalFinance.Web.Models;
using PersonalFinance.Web.Models.Enums;

namespace PersonalFinance.Web.Repositories.Interfaces
{
    public interface ICategoryRepository
    {
        Task<IEnumerable<Category>> GetAllAsync(CategoryType? type = null);
        Task<Category?> GetByIdAsync(int id);
        Task<bool> ExistsByNameAndTypeAsync(string name, CategoryType type, int? excludeId = null);
        Task<bool> HasTransactionsAsync(int categoryId);
        Task AddAsync(Category category);
        Task UpdateAsync(Category category);
        Task DeleteAsync(Category category);
    }
}
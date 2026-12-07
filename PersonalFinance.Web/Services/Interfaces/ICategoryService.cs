using PersonalFinance.Web.Models;
using PersonalFinance.Web.Models.Enums;

namespace PersonalFinance.Web.Services.Interfaces
{
    public interface ICategoryService
    {
        Task<IEnumerable<Category>> GetAllAsync(CategoryType? type = null);
        Task<Category?> GetByIdAsync(int id);
        Task<Category> CreateAsync(Category category);
        Task UpdateAsync(Category category);
        Task DeleteAsync(int id);
    }
}
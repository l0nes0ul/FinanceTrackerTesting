using PersonalFinance.Web.Models;
using PersonalFinance.Web.Models.Enums;
using PersonalFinance.Web.Repositories.Interfaces;
using PersonalFinance.Web.Services.Exceptions;
using PersonalFinance.Web.Services.Interfaces;

namespace PersonalFinance.Web.Services
{
    public class CategoryService : ICategoryService
    {
        private readonly ICategoryRepository _categoryRepository;

        public CategoryService(ICategoryRepository categoryRepository)
        {
            _categoryRepository = categoryRepository;
        }

        public Task<IEnumerable<Category>> GetAllAsync(CategoryType? type = null)
        {
            return _categoryRepository.GetAllAsync(type);
        }

        public Task<Category?> GetByIdAsync(int id)
        {
            return _categoryRepository.GetByIdAsync(id);
        }

        public async Task<Category> CreateAsync(Category category)
        {
            ArgumentNullException.ThrowIfNull(category);

            var normalizedName = category.Name?.Trim() ?? string.Empty;
            ValidateCategoryFields(normalizedName, category.Type, category.MonthlyLimit);

            if (await _categoryRepository.ExistsByNameAndTypeAsync(normalizedName, category.Type))
            {
                throw new BusinessRuleException(
                    $"A {category.Type.ToString().ToLowerInvariant()} category named '{normalizedName}' already exists.");
            }

            category.Name = normalizedName;

            await _categoryRepository.AddAsync(category);
            return category;
        }

        public async Task UpdateAsync(Category category)
        {
            ArgumentNullException.ThrowIfNull(category);

            var existing = await _categoryRepository.GetByIdAsync(category.Id)
                ?? throw new KeyNotFoundException($"Category with ID {category.Id} was not found.");

            var normalizedName = category.Name?.Trim() ?? string.Empty;
            ValidateCategoryFields(normalizedName, category.Type, category.MonthlyLimit);

            if (existing.Type != category.Type && await _categoryRepository.HasTransactionsAsync(existing.Id))
            {
                throw new BusinessRuleException(
                    "Cannot change the type of a category that already has transactions.");
            }

            if (await _categoryRepository.ExistsByNameAndTypeAsync(normalizedName, category.Type, existing.Id))
            {
                throw new BusinessRuleException(
                    $"A {category.Type.ToString().ToLowerInvariant()} category named '{normalizedName}' already exists.");
            }

            existing.Name = normalizedName;
            existing.Type = category.Type;
            existing.MonthlyLimit = category.MonthlyLimit;

            await _categoryRepository.UpdateAsync(existing);
        }

        public async Task DeleteAsync(int id)
        {
            var existing = await _categoryRepository.GetByIdAsync(id)
                ?? throw new KeyNotFoundException($"Category with ID {id} was not found.");

            if (await _categoryRepository.HasTransactionsAsync(id))
            {
                throw new BusinessRuleException("Cannot delete a category that has linked transactions.");
            }

            await _categoryRepository.DeleteAsync(existing);
        }

        private static void ValidateCategoryFields(string name, CategoryType type, decimal? monthlyLimit)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                throw new BusinessRuleException("Category name cannot be empty.");
            }

            if (type == CategoryType.Income && monthlyLimit.HasValue)
            {
                throw new BusinessRuleException("Monthly limit can only be set for expense categories.");
            }

            if (monthlyLimit.HasValue && monthlyLimit.Value <= 0)
            {
                throw new BusinessRuleException("Monthly limit must be greater than zero.");
            }
        }
    }
}
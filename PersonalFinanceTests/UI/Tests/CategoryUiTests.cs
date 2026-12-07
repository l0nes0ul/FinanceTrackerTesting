using PersonalFinanceTests.UI.Infrastructure;
using PersonalFinanceTests.UI.Pages;

namespace PersonalFinanceTests.UI.Tests
{
    [Collection("UiTests")]
    public class CategoryUiTests : UiTestBase
    {
        public CategoryUiTests(AppServerFixture server) : base(server)
        {
        }

        /// <summary>
        /// Перевіряє фільтрацію категорій за типом Income та Expense.
        /// </summary>
        [Fact]
        public void FilterCategories_IncomeAndExpenseTabs_DisplaysMatchingTypesOnly()
        {
            // Arrange
            var categoriesPage = new CategoriesPage(Driver, BaseUrl);
            categoriesPage.Open();

            // Act 1
            categoriesPage.FilterByIncome();
            var incomeTypes = categoriesPage.GetDisplayedCategoryTypes();

            // Assert 1
            Assert.NotEmpty(incomeTypes);
            Assert.All(incomeTypes, type => Assert.Equal("Income", type));

            // Act 2
            categoriesPage.FilterByExpense();
            var expenseTypes = categoriesPage.GetDisplayedCategoryTypes();

            // Assert 2
            Assert.NotEmpty(expenseTypes);
            Assert.All(expenseTypes, type => Assert.Equal("Expense", type));
        }

        /// <summary>
        /// Перевіряє сценарій створення категорії витрат із лімітом, оновлення ліміту та видалення.
        /// </summary>
        [Fact]
        public void CategoryLifecycle_CreateEditLimitAndDelete_CompletesSuccessfully()
        {
            // Arrange
            var categoriesPage = new CategoriesPage(Driver, BaseUrl);
            var categoryName = $"Health {UniqueSuffix()}";

            // Act 1
            categoriesPage.Open();
            categoriesPage.OpenCreateForm();
            categoriesPage.SubmitCategoryForm(categoryName, "Expense", 1500m);

            // Assert 1
            Assert.True(categoriesPage.HasCategory(categoryName));
            Assert.Equal("$1,500.00", categoriesPage.GetCategoryLimit(categoryName));

            // Act 2
            categoriesPage.OpenEditForm(categoryName);
            categoriesPage.SubmitCategoryForm(categoryName, "Expense", 2200m);

            // Assert 2
            Assert.Equal("$2,200.00", categoriesPage.GetCategoryLimit(categoryName));

            // Act 3
            categoriesPage.DeleteCategory(categoryName);

            // Assert 3
            Assert.Contains("deleted successfully", categoriesPage.GetSuccessAlert());
            Assert.False(categoriesPage.HasCategory(categoryName));
        }

        /// <summary>
        /// Перевіряє заборону встановлення місячного ліміту для категорії доходу.
        /// </summary>
        [Fact]
        public void CreateCategory_IncomeWithMonthlyLimit_DisplaysValidationError()
        {
            // Arrange
            var categoriesPage = new CategoriesPage(Driver, BaseUrl);
            categoriesPage.Open();
            categoriesPage.OpenCreateForm();

            // Act
            categoriesPage.SubmitCategoryForm($"Bonus {UniqueSuffix()}", "Income", 1000m);

            // Assert
            Assert.Contains("only be set for expense categories", categoriesPage.GetValidationSummaryText());
        }

        /// <summary>
        /// Перевіряє заборону видалення категорії, що використовується у транзакціях.
        /// </summary>
        [Fact]
        public void DeleteCategory_CategoryWithTransactions_DisplaysErrorAlert()
        {
            // Arrange
            var categoriesPage = new CategoriesPage(Driver, BaseUrl);
            categoriesPage.Open();

            // Act
            categoriesPage.DeleteCategory("Groceries");

            // Assert
            Assert.Contains("Cannot delete a category", categoriesPage.GetErrorAlert());
            Assert.True(categoriesPage.HasCategory("Groceries"));
        }
    }
}
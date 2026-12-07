using Moq;
using PersonalFinance.Web.Models;
using PersonalFinance.Web.Models.Enums;
using PersonalFinance.Web.Repositories.Interfaces;
using PersonalFinance.Web.Services;
using PersonalFinance.Web.Services.Exceptions;

namespace PersonalFinanceTests.Unit
{
    public class CategoryServiceTests
    {
        private static (CategoryService Service, Mock<ICategoryRepository> RepositoryMock) CreateSut()
        {
            var repositoryMock = new Mock<ICategoryRepository>();
            var service = new CategoryService(repositoryMock.Object);
            return (service, repositoryMock);
        }

        private static Category CreateCategory(
            int id = 1,
            string name = "Groceries",
            CategoryType type = CategoryType.Expense,
            decimal? monthlyLimit = 5000m)
        {
            return new Category
            {
                Id = id,
                Name = name,
                Type = type,
                MonthlyLimit = monthlyLimit
            };
        }

        /// <summary>
        /// Перевіряє збереження валідної категорії витрат із місячним лімітом.
        /// </summary>
        [Fact]
        public async Task CreateAsync_ValidExpenseCategoryWithLimit_CallsRepositoryAddOnce()
        {
            // Arrange
            var (service, repositoryMock) = CreateSut();
            var category = CreateCategory(name: "Health", type: CategoryType.Expense, monthlyLimit: 3000m);
            repositoryMock
                .Setup(r => r.ExistsByNameAndTypeAsync("Health", CategoryType.Expense, null))
                .ReturnsAsync(false);

            // Act
            await service.CreateAsync(category);

            // Assert
            repositoryMock.Verify(r => r.AddAsync(category), Times.Once);
        }

        /// <summary>
        /// Перевіряє обрізання пробілів у назві категорії доходу.
        /// </summary>
        [Fact]
        public async Task CreateAsync_ValidIncomeCategory_TrimsCategoryName()
        {
            // Arrange
            var (service, repositoryMock) = CreateSut();
            var category = CreateCategory(name: "  Dividends  ", type: CategoryType.Income, monthlyLimit: null);
            repositoryMock
                .Setup(r => r.ExistsByNameAndTypeAsync("Dividends", CategoryType.Income, null))
                .ReturnsAsync(false);

            // Act
            var created = await service.CreateAsync(category);

            // Assert
            Assert.Equal("Dividends", created.Name);
        }

        /// <summary>
        /// Перевіряє заборону створення категорії з порожньою назвою.
        /// </summary>
        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        public async Task CreateAsync_EmptyOrWhitespaceName_ThrowsBusinessRuleException(string invalidName)
        {
            // Arrange
            var (service, _) = CreateSut();
            var category = CreateCategory(name: invalidName);

            // Act & Assert
            await Assert.ThrowsAsync<BusinessRuleException>(() => service.CreateAsync(category));
        }

        /// <summary>
        /// Перевіряє заборону встановлення місячного ліміту для категорії доходу.
        /// </summary>
        [Fact]
        public async Task CreateAsync_IncomeCategoryWithMonthlyLimit_ThrowsBusinessRuleException()
        {
            // Arrange
            var (service, _) = CreateSut();
            var category = CreateCategory(name: "Bonus", type: CategoryType.Income, monthlyLimit: 1000m);

            // Act & Assert
            await Assert.ThrowsAsync<BusinessRuleException>(() => service.CreateAsync(category));
        }

        /// <summary>
        /// Перевіряє заборону встановлення нульового або від'ємного місячного ліміту.
        /// </summary>
        [Theory]
        [InlineData(0)]
        [InlineData(-500)]
        public async Task CreateAsync_NonPositiveMonthlyLimit_ThrowsBusinessRuleException(int invalidLimit)
        {
            // Arrange
            var (service, _) = CreateSut();
            var category = CreateCategory(name: "Utilities", type: CategoryType.Expense, monthlyLimit: invalidLimit);

            // Act & Assert
            await Assert.ThrowsAsync<BusinessRuleException>(() => service.CreateAsync(category));
        }

        /// <summary>
        /// Перевіряє заборону дублювання назви категорії в межах одного типу.
        /// </summary>
        [Fact]
        public async Task CreateAsync_DuplicateNameAndType_ThrowsBusinessRuleException()
        {
            // Arrange
            var (service, repositoryMock) = CreateSut();
            var category = CreateCategory(name: "Groceries", type: CategoryType.Expense);
            repositoryMock
                .Setup(r => r.ExistsByNameAndTypeAsync("Groceries", CategoryType.Expense, null))
                .ReturnsAsync(true);

            // Act & Assert
            await Assert.ThrowsAsync<BusinessRuleException>(() => service.CreateAsync(category));
        }

        /// <summary>
        /// Перевіряє успішне оновлення ліміту категорії.
        /// </summary>
        [Fact]
        public async Task UpdateAsync_ValidCategoryChanges_UpdatesMonthlyLimit()
        {
            // Arrange
            var (service, repositoryMock) = CreateSut();
            var existing = CreateCategory(id: 2, name: "Transport", type: CategoryType.Expense, monthlyLimit: 1500m);
            var updated = CreateCategory(id: 2, name: "Transport", type: CategoryType.Expense, monthlyLimit: 2500m);
            repositoryMock.Setup(r => r.GetByIdAsync(2)).ReturnsAsync(existing);
            repositoryMock
                .Setup(r => r.ExistsByNameAndTypeAsync("Transport", CategoryType.Expense, 2))
                .ReturnsAsync(false);

            // Act
            await service.UpdateAsync(updated);

            // Assert
            Assert.Equal(2500m, existing.MonthlyLimit);
        }

        /// <summary>
        /// Перевіряє заборону зміни типу категорії, якщо за нею вже існують транзакції.
        /// </summary>
        [Fact]
        public async Task UpdateAsync_TypeChangedWithLinkedTransactions_ThrowsBusinessRuleException()
        {
            // Arrange
            var (service, repositoryMock) = CreateSut();
            var existing = CreateCategory(id: 3, name: "Salary", type: CategoryType.Income, monthlyLimit: null);
            var updated = CreateCategory(id: 3, name: "Salary", type: CategoryType.Expense, monthlyLimit: 1000m);
            repositoryMock.Setup(r => r.GetByIdAsync(3)).ReturnsAsync(existing);
            repositoryMock.Setup(r => r.HasTransactionsAsync(3)).ReturnsAsync(true);

            // Act & Assert
            await Assert.ThrowsAsync<BusinessRuleException>(() => service.UpdateAsync(updated));
        }

        /// <summary>
        /// Перевіряє помилку при спробі оновити неіснуючу категорію.
        /// </summary>
        [Fact]
        public async Task UpdateAsync_NonExistentCategory_ThrowsKeyNotFoundException()
        {
            // Arrange
            var (service, repositoryMock) = CreateSut();
            var updated = CreateCategory(id: 77, name: "Unknown");
            repositoryMock.Setup(r => r.GetByIdAsync(77)).ReturnsAsync((Category?)null);

            // Act & Assert
            await Assert.ThrowsAsync<KeyNotFoundException>(() => service.UpdateAsync(updated));
        }

        /// <summary>
        /// Перевіряє успішне видалення категорії без транзакцій.
        /// </summary>
        [Fact]
        public async Task DeleteAsync_CategoryWithoutTransactions_CallsRepositoryDeleteOnce()
        {
            // Arrange
            var (service, repositoryMock) = CreateSut();
            var existing = CreateCategory(id: 5);
            repositoryMock.Setup(r => r.GetByIdAsync(5)).ReturnsAsync(existing);
            repositoryMock.Setup(r => r.HasTransactionsAsync(5)).ReturnsAsync(false);

            // Act
            await service.DeleteAsync(5);

            // Assert
            repositoryMock.Verify(r => r.DeleteAsync(existing), Times.Once);
        }

        /// <summary>
        /// Перевіряє заборону видалення категорії з прив'язаними транзакціями.
        /// </summary>
        [Fact]
        public async Task DeleteAsync_CategoryWithTransactions_ThrowsBusinessRuleException()
        {
            // Arrange
            var (service, repositoryMock) = CreateSut();
            var existing = CreateCategory(id: 5);
            repositoryMock.Setup(r => r.GetByIdAsync(5)).ReturnsAsync(existing);
            repositoryMock.Setup(r => r.HasTransactionsAsync(5)).ReturnsAsync(true);

            // Act & Assert
            await Assert.ThrowsAsync<BusinessRuleException>(() => service.DeleteAsync(5));
        }

        /// <summary>
        /// Перевіряє помилку при спробі видалити неіснуючу категорію.
        /// </summary>
        [Fact]
        public async Task DeleteAsync_NonExistentCategory_ThrowsKeyNotFoundException()
        {
            // Arrange
            var (service, repositoryMock) = CreateSut();
            repositoryMock.Setup(r => r.GetByIdAsync(99)).ReturnsAsync((Category?)null);

            // Act & Assert
            await Assert.ThrowsAsync<KeyNotFoundException>(() => service.DeleteAsync(99));
        }
    }
}
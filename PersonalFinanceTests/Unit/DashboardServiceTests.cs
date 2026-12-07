using Moq;
using PersonalFinance.Web.Models;
using PersonalFinance.Web.Models.Enums;
using PersonalFinance.Web.Repositories.Interfaces;
using PersonalFinance.Web.Services;

namespace PersonalFinanceTests.Unit
{
    public class DashboardServiceTests
    {
        private static (
            DashboardService Service,
            Mock<IAccountRepository> AccountRepoMock,
            Mock<ICategoryRepository> CategoryRepoMock,
            Mock<ITransactionRepository> TransactionRepoMock) CreateSut()
        {
            var accountRepoMock = new Mock<IAccountRepository>();
            var categoryRepoMock = new Mock<ICategoryRepository>();
            var transactionRepoMock = new Mock<ITransactionRepository>();

            var service = new DashboardService(
                accountRepoMock.Object,
                categoryRepoMock.Object,
                transactionRepoMock.Object);

            return (service, accountRepoMock, categoryRepoMock, transactionRepoMock);
        }

        /// <summary>
        /// Перевіряє коректний підрахунок загального балансу активних рахунків.
        /// </summary>
        [Fact]
        public async Task GetSummaryAsync_ActiveAccountsExist_SumsTotalBalance()
        {
            // Arrange
            var (service, accountRepoMock, _, _) = CreateSut();
            var accounts = new List<Account>
            {
                new() {Id = 1, Name = "Card", Balance = 1200m},
                new() {Id = 2, Name = "Cash", Balance = 350m}
            };
            accountRepoMock.Setup(r => r.GetAllAsync(false)).ReturnsAsync(accounts);

            // Act
            var summary = await service.GetSummaryAsync(2026, 11);

            // Assert
            Assert.Equal(1550m, summary.TotalBalance);
        }

        /// <summary>
        /// Перевіряє коректний розрахунок чистого грошового потоку за місяць (доходи мінус витрати).
        /// </summary>
        [Fact]
        public async Task GetSummaryAsync_IncomeAndExpenseTransactions_CalculatesMonthlyNet()
        {
            // Arrange
            var (service, _, _, transactionRepoMock) = CreateSut();
            var incomeCategory = new Category {Id = 1, Name = "Salary", Type = CategoryType.Income};
            var expenseCategory = new Category {Id = 2, Name = "Groceries", Type = CategoryType.Expense};
            var transactions = new List<Transaction>
            {
                new() {Id = 1, CategoryId = 1, Category = incomeCategory, Amount = 5000m},
                new() {Id = 2, CategoryId = 2, Category = expenseCategory, Amount = 1800m}
            };
            transactionRepoMock.Setup(r => r.GetByMonthAsync(2026, 11)).ReturnsAsync(transactions);

            // Act
            var summary = await service.GetSummaryAsync(2026, 11);

            // Assert
            Assert.Equal(3200m, summary.MonthlyNet);
        }

        /// <summary>
        /// Перевіряє визначення перевищення ліміту витрат для категорії на дашборді.
        /// </summary>
        [Fact]
        public async Task GetSummaryAsync_CategorySpendingOverLimit_MarksBudgetAsExceeded()
        {
            // Arrange
            var (service, _, categoryRepoMock, transactionRepoMock) = CreateSut();
            var entertainment = new Category
            {
                Id = 5,
                Name = "Entertainment",
                Type = CategoryType.Expense,
                MonthlyLimit = 1000m
            };
            var transactions = new List<Transaction>
            {
                new() {Id = 1, CategoryId = 5, Category = entertainment, Amount = 1250m}
            };
            categoryRepoMock.Setup(r => r.GetAllAsync(CategoryType.Expense)).ReturnsAsync(new[] {entertainment});
            transactionRepoMock.Setup(r => r.GetByMonthAsync(2026, 11)).ReturnsAsync(transactions);

            // Act
            var summary = await service.GetSummaryAsync(2026, 11);

            // Assert
            Assert.True(summary.BudgetStatuses.First().IsExceeded);
        }

        /// <summary>
        /// Перевіряє розрахунок відсотка використання місячного бюджету.
        /// </summary>
        [Fact]
        public async Task GetSummaryAsync_CategorySpendingWithinLimit_CalculatesUsagePercentage()
        {
            // Arrange
            var (service, _, categoryRepoMock, transactionRepoMock) = CreateSut();
            var groceries = new Category
            {
                Id = 3,
                Name = "Groceries",
                Type = CategoryType.Expense,
                MonthlyLimit = 2000m
            };
            var transactions = new List<Transaction>
            {
                new() {Id = 1, CategoryId = 3, Category = groceries, Amount = 500m}
            };
            categoryRepoMock.Setup(r => r.GetAllAsync(CategoryType.Expense)).ReturnsAsync(new[] {groceries});
            transactionRepoMock.Setup(r => r.GetByMonthAsync(2026, 11)).ReturnsAsync(transactions);

            // Act
            var summary = await service.GetSummaryAsync(2026, 11);

            // Assert
            Assert.Equal(25.0m, summary.BudgetStatuses.First().UsagePercentage);
        }

        /// <summary>
        /// Перевіряє валідацію некоректного року.
        /// </summary>
        [Theory]
        [InlineData(1999)]
        [InlineData(2101)]
        public async Task GetSummaryAsync_InvalidYear_ThrowsArgumentOutOfRangeException(int invalidYear)
        {
            // Arrange
            var (service, _, _, _) = CreateSut();

            // Act & Assert
            await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => service.GetSummaryAsync(invalidYear, 6));
        }

        /// <summary>
        /// Перевіряє валідацію некоректного номера місяця.
        /// </summary>
        [Theory]
        [InlineData(0)]
        [InlineData(13)]
        public async Task GetSummaryAsync_InvalidMonth_ThrowsArgumentOutOfRangeException(int invalidMonth)
        {
            // Arrange
            var (service, _, _, _) = CreateSut();

            // Act & Assert
            await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => service.GetSummaryAsync(2026, invalidMonth));
        }
    }
}
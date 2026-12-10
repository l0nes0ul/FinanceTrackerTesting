using Moq;
using PersonalFinance.Web.Models;
using PersonalFinance.Web.Models.Enums;
using PersonalFinance.Web.Repositories.Interfaces;
using PersonalFinance.Web.Services;
using PersonalFinance.Web.Services.Exceptions;

namespace PersonalFinanceTests.Unit
{
    public class TransactionServiceTests
    {
        private static (
            TransactionService Service,
            Mock<ITransactionRepository> TransactionRepoMock,
            Mock<IAccountRepository> AccountRepoMock,
            Mock<ICategoryRepository> CategoryRepoMock) CreateSut()
        {
            var transactionRepoMock = new Mock<ITransactionRepository>();
            var accountRepoMock = new Mock<IAccountRepository>();
            var categoryRepoMock = new Mock<ICategoryRepository>();

            var service = new TransactionService(
                transactionRepoMock.Object,
                accountRepoMock.Object,
                categoryRepoMock.Object);

            return (service, transactionRepoMock, accountRepoMock, categoryRepoMock);
        }

        private static Account CreateAccount(int id = 1, decimal balance = 1000m, bool isArchived = false)
        {
            return new Account
            {
                Id = id,
                Name = "Main Card",
                Type = AccountType.Card,
                Balance = balance,
                IsArchived = isArchived
            };
        }

        private static Category CreateCategory(
            int id = 1,
            string name = "Groceries",
            CategoryType type = CategoryType.Expense,
            decimal? monthlyLimit = 2000m)
        {
            return new Category
            {
                Id = id,
                Name = name,
                Type = type,
                MonthlyLimit = monthlyLimit
            };
        }

        private static Transaction CreateTransaction(
            int id = 1,
            int accountId = 1,
            int categoryId = 1,
            decimal amount = 250m,
            DateTime? date = null)
        {
            return new Transaction
            {
                Id = id,
                AccountId = accountId,
                CategoryId = categoryId,
                Amount = amount,
                Date = date ?? DateTime.Today,
                Description = "Test transaction"
            };
        }

        /// <summary>
        /// Перевіряє збільшення балансу рахунку при створенні доходу.
        /// </summary>
        [Fact]
        public async Task CreateAsync_IncomeTransaction_IncreasesAccountBalance()
        {
            // Arrange
            var (service, _, accountRepoMock, categoryRepoMock) = CreateSut();
            var account = CreateAccount(id: 1, balance: 1000m);
            var category = CreateCategory(id: 10, name: "Salary", type: CategoryType.Income, monthlyLimit: null);
            var transaction = CreateTransaction(accountId: 1, categoryId: 10, amount: 500m);

            accountRepoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(account);
            categoryRepoMock.Setup(r => r.GetByIdAsync(10)).ReturnsAsync(category);

            // Act
            await service.CreateAsync(transaction);

            // Assert
            Assert.Equal(1500m, account.Balance);
        }

        /// <summary>
        /// Перевіряє зменшення балансу рахунку при створенні витрати.
        /// </summary>
        [Fact]
        public async Task CreateAsync_ExpenseTransaction_DecreasesAccountBalance()
        {
            // Arrange
            var (service, _, accountRepoMock, categoryRepoMock) = CreateSut();
            var account = CreateAccount(id: 1, balance: 1000m);
            var category = CreateCategory(id: 20, name: "Groceries", type: CategoryType.Expense, monthlyLimit: 2000m);
            var transaction = CreateTransaction(accountId: 1, categoryId: 20, amount: 300m);

            accountRepoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(account);
            categoryRepoMock.Setup(r => r.GetByIdAsync(20)).ReturnsAsync(category);

            // Act
            await service.CreateAsync(transaction);

            // Assert
            Assert.Equal(700m, account.Balance);
        }

        /// <summary>
        /// Перевіряє встановлення прапорця перевищення бюджету, коли витрати перевищують ліміт категорії.
        /// </summary>
        [Fact]
        public async Task CreateAsync_ExpenseExceedingMonthlyLimit_SetsBudgetLimitExceededTrue()
        {
            // Arrange
            var (service, transactionRepoMock, accountRepoMock, categoryRepoMock) = CreateSut();
            var account = CreateAccount(id: 1, balance: 5000m);
            var category = CreateCategory(id: 20, name: "Entertainment", type: CategoryType.Expense, monthlyLimit: 1000m);
            var transaction = CreateTransaction(accountId: 1, categoryId: 20, amount: 400m);

            accountRepoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(account);
            categoryRepoMock.Setup(r => r.GetByIdAsync(20)).ReturnsAsync(category);
            transactionRepoMock
                .Setup(r => r.GetMonthlySpentByCategoryAsync(20, transaction.Date.Year, transaction.Date.Month, null))
                .ReturnsAsync(750m);

            // Act
            var result = await service.CreateAsync(transaction);

            // Assert
            Assert.True(result.BudgetLimitExceeded);
        }

        /// <summary>
        /// Перевіряє відсутність попередження, коли витрати залишаються в межах місячного ліміту.
        /// </summary>
        [Fact]
        public async Task CreateAsync_ExpenseWithinMonthlyLimit_SetsBudgetLimitExceededFalse()
        {
            // Arrange
            var (service, transactionRepoMock, accountRepoMock, categoryRepoMock) = CreateSut();
            var account = CreateAccount(id: 1, balance: 5000m);
            var category = CreateCategory(id: 20, name: "Groceries", type: CategoryType.Expense, monthlyLimit: 1000m);
            var transaction = CreateTransaction(accountId: 1, categoryId: 20, amount: 250m);

            accountRepoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(account);
            categoryRepoMock.Setup(r => r.GetByIdAsync(20)).ReturnsAsync(category);
            transactionRepoMock
                .Setup(r => r.GetMonthlySpentByCategoryAsync(20, transaction.Date.Year, transaction.Date.Month, null))
                .ReturnsAsync(500m);

            // Act
            var result = await service.CreateAsync(transaction);

            // Assert
            Assert.False(result.BudgetLimitExceeded);
        }

        /// <summary>
        /// Перевіряє заборону створення транзакції з нульовою або від'ємною сумою.
        /// </summary>
        [Theory]
        [InlineData(0)]
        [InlineData(-75)]
        public async Task CreateAsync_NonPositiveAmount_ThrowsBusinessRuleException(int invalidAmount)
        {
            // Arrange
            var (service, _, _, _) = CreateSut();
            var transaction = CreateTransaction(amount: invalidAmount);

            // Act & Assert
            await Assert.ThrowsAsync<BusinessRuleException>(() => service.CreateAsync(transaction));
        }

        /// <summary>
        /// Перевіряє заборону створення транзакції з датою у майбутньому.
        /// </summary>
        [Fact]
        public async Task CreateAsync_FutureDate_ThrowsBusinessRuleException()
        {
            // Arrange
            var (service, _, _, _) = CreateSut();
            var transaction = CreateTransaction(date: DateTime.Today.AddDays(1));

            // Act & Assert
            await Assert.ThrowsAsync<BusinessRuleException>(() => service.CreateAsync(transaction));
        }

        /// <summary>
        /// Перевіряє заборону додавання транзакції до архівного рахунку.
        /// </summary>
        [Fact]
        public async Task CreateAsync_ArchivedAccount_ThrowsBusinessRuleException()
        {
            // Arrange
            var (service, _, accountRepoMock, _) = CreateSut();
            var archivedAccount = CreateAccount(id: 1, balance: 1000m, isArchived: true);
            var transaction = CreateTransaction(accountId: 1, amount: 100m);
            accountRepoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(archivedAccount);

            // Act & Assert
            await Assert.ThrowsAsync<BusinessRuleException>(() => service.CreateAsync(transaction));
        }

        /// <summary>
        /// Перевіряє заборону витрати, яка перевищує поточний баланс рахунку.
        /// </summary>
        [Fact]
        public async Task CreateAsync_ExpenseExceedingAccountBalance_ThrowsBusinessRuleException()
        {
            // Arrange
            var (service, _, accountRepoMock, categoryRepoMock) = CreateSut();
            var account = CreateAccount(id: 1, balance: 200m);
            var category = CreateCategory(id: 20, type: CategoryType.Expense);
            var transaction = CreateTransaction(accountId: 1, categoryId: 20, amount: 350m);

            accountRepoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(account);
            categoryRepoMock.Setup(r => r.GetByIdAsync(20)).ReturnsAsync(category);

            // Act & Assert
            await Assert.ThrowsAsync<BusinessRuleException>(() => service.CreateAsync(transaction));
        }

        /// <summary>
        /// Перевіряє помилку при створенні транзакції з неіснуючою категорією.
        /// </summary>
        [Fact]
        public async Task CreateAsync_MissingCategory_ThrowsKeyNotFoundException()
        {
            // Arrange
            var (service, _, accountRepoMock, categoryRepoMock) = CreateSut();
            var account = CreateAccount(id: 1, balance: 1000m);
            var transaction = CreateTransaction(accountId: 1, categoryId: 404, amount: 100m);

            accountRepoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(account);
            categoryRepoMock.Setup(r => r.GetByIdAsync(404)).ReturnsAsync((Category?)null);

            // Act & Assert
            await Assert.ThrowsAsync<KeyNotFoundException>(() => service.CreateAsync(transaction));
        }

        /// <summary>
        /// Перевіряє перерахунок балансу при редагуванні суми витрати в межах одного рахунку.
        /// </summary>
        [Fact]
        public async Task UpdateAsync_SameAccountChangedExpenseAmount_RecalculatesAccountBalance()
        {
            // Arrange
            var (service, transactionRepoMock, accountRepoMock, categoryRepoMock) = CreateSut();
            var account = CreateAccount(id: 1, balance: 800m);
            var category = CreateCategory(id: 20, type: CategoryType.Expense);
            var existing = CreateTransaction(id: 5, accountId: 1, categoryId: 20, amount: 200m);
            var updated = CreateTransaction(id: 5, accountId: 1, categoryId: 20, amount: 350m);

            transactionRepoMock.Setup(r => r.GetByIdAsync(5)).ReturnsAsync(existing);
            accountRepoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(account);
            categoryRepoMock.Setup(r => r.GetByIdAsync(20)).ReturnsAsync(category);

            // Act
            await service.UpdateAsync(updated);

            // Assert
            Assert.Equal(650m, account.Balance);
        }

        /// <summary>
        /// Перевіряє відкат балансу початкового рахунку при перенесенні витрати на інший рахунок.
        /// </summary>
        [Fact]
        public async Task UpdateAsync_ExpenseMovedToAnotherAccount_RestoresOriginalAccountBalance()
        {
            // Arrange
            var (service, transactionRepoMock, accountRepoMock, categoryRepoMock) = CreateSut();
            var oldAccount = CreateAccount(id: 1, balance: 800m);
            var newAccount = CreateAccount(id: 2, balance: 1000m);
            var category = CreateCategory(id: 20, type: CategoryType.Expense);
            var existing = CreateTransaction(id: 5, accountId: 1, categoryId: 20, amount: 200m);
            var updated = CreateTransaction(id: 5, accountId: 2, categoryId: 20, amount: 200m);

            transactionRepoMock.Setup(r => r.GetByIdAsync(5)).ReturnsAsync(existing);
            accountRepoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(oldAccount);
            accountRepoMock.Setup(r => r.GetByIdAsync(2)).ReturnsAsync(newAccount);
            categoryRepoMock.Setup(r => r.GetByIdAsync(20)).ReturnsAsync(category);

            // Act
            await service.UpdateAsync(updated);

            // Assert
            Assert.Equal(1000m, oldAccount.Balance);
        }

        /// <summary>
        /// Перевіряє списання з цільового рахунку при перенесенні витрати на інший рахунок.
        /// </summary>
        [Fact]
        public async Task UpdateAsync_ExpenseMovedToAnotherAccount_DeductsTargetAccountBalance()
        {
            // Arrange
            var (service, transactionRepoMock, accountRepoMock, categoryRepoMock) = CreateSut();
            var oldAccount = CreateAccount(id: 1, balance: 800m);
            var newAccount = CreateAccount(id: 2, balance: 1000m);
            var category = CreateCategory(id: 20, type: CategoryType.Expense);
            var existing = CreateTransaction(id: 5, accountId: 1, categoryId: 20, amount: 200m);
            var updated = CreateTransaction(id: 5, accountId: 2, categoryId: 20, amount: 200m);

            transactionRepoMock.Setup(r => r.GetByIdAsync(5)).ReturnsAsync(existing);
            accountRepoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(oldAccount);
            accountRepoMock.Setup(r => r.GetByIdAsync(2)).ReturnsAsync(newAccount);
            categoryRepoMock.Setup(r => r.GetByIdAsync(20)).ReturnsAsync(category);

            // Act
            await service.UpdateAsync(updated);

            // Assert
            Assert.Equal(800m, newAccount.Balance);
        }

        /// <summary>
        /// Перевіряє повернення суми витрати на рахунок після її видалення.
        /// </summary>
        [Fact]
        public async Task DeleteAsync_ExpenseTransaction_RestoresAccountBalance()
        {
            // Arrange
            var (service, transactionRepoMock, accountRepoMock, categoryRepoMock) = CreateSut();
            var account = CreateAccount(id: 1, balance: 700m);
            var category = CreateCategory(id: 20, type: CategoryType.Expense);
            var existing = CreateTransaction(id: 9, accountId: 1, categoryId: 20, amount: 300m);

            transactionRepoMock.Setup(r => r.GetByIdAsync(9)).ReturnsAsync(existing);
            accountRepoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(account);
            categoryRepoMock.Setup(r => r.GetByIdAsync(20)).ReturnsAsync(category);

            // Act
            await service.DeleteAsync(9);

            // Assert
            Assert.Equal(1000m, account.Balance);
        }

        /// <summary>
        /// Перевіряє заборону видалення доходу, якщо це зробить баланс рахунку від'ємним.
        /// </summary>
        [Fact]
        public async Task DeleteAsync_IncomeExceedingCurrentBalance_ThrowsBusinessRuleException()
        {
            // Arrange
            var (service, transactionRepoMock, accountRepoMock, categoryRepoMock) = CreateSut();
            var account = CreateAccount(id: 1, balance: 400m);
            var category = CreateCategory(id: 10, name: "Salary", type: CategoryType.Income, monthlyLimit: null);
            var existing = CreateTransaction(id: 9, accountId: 1, categoryId: 10, amount: 1000m);

            transactionRepoMock.Setup(r => r.GetByIdAsync(9)).ReturnsAsync(existing);
            accountRepoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(account);
            categoryRepoMock.Setup(r => r.GetByIdAsync(10)).ReturnsAsync(category);

            // Act & Assert
            await Assert.ThrowsAsync<BusinessRuleException>(() => service.DeleteAsync(9));
        }

        /// <summary>
        /// Перевіряє помилку при спробі видалити неіснуючу транзакцію.
        /// </summary>
        [Fact]
        public async Task DeleteAsync_NonExistentTransaction_ThrowsKeyNotFoundException()
        {
            // Arrange
            var (service, transactionRepoMock, _, _) = CreateSut();
            transactionRepoMock.Setup(r => r.GetByIdAsync(999)).ReturnsAsync((Transaction?)null);

            // Act & Assert
            await Assert.ThrowsAsync<KeyNotFoundException>(() => service.DeleteAsync(999));
        }

        /// <summary>
        /// Перевіряє, що витрата, після якої сума витрат дорівнює місячному ліміту категорії, не перевищує бюджет.
        /// </summary>
        [Fact]
        public async Task CreateAsync_ExpenseEqualToExactMonthlyLimit_SetsBudgetLimitExceededFalse()
        {
            // Arrange
            var (service, transactionRepoMock, accountRepoMock, categoryRepoMock) = CreateSut();
            var account = CreateAccount(id: 1, balance: 5000m);
            var category = CreateCategory(id: 20, name: "Groceries", type: CategoryType.Expense, monthlyLimit: 1000m);
            var transaction = CreateTransaction(accountId: 1, categoryId: 20, amount: 400m);

            accountRepoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(account);
            categoryRepoMock.Setup(r => r.GetByIdAsync(20)).ReturnsAsync(category);
            transactionRepoMock
                .Setup(r => r.GetMonthlySpentByCategoryAsync(20, transaction.Date.Year, transaction.Date.Month, null))
                .ReturnsAsync(600m);

            // Act
            var result = await service.CreateAsync(transaction);

            // Assert
            Assert.False(result.BudgetLimitExceeded);
        }

        /// <summary>
        /// Перевіряє, що витрата, яка дорівнює всьому поточному балансу рахунку, встановлює баланс в нуль.
        /// </summary>
        [Fact]
        public async Task CreateAsync_ExpenseEqualToExactAccountBalance_SetsAccountBalanceToZero()
        {
            // Arrange
            var (service, _, accountRepoMock, categoryRepoMock) = CreateSut();
            var account = CreateAccount(id: 1, balance: 350m);
            var category = CreateCategory(id: 20, name: "Utilities", type: CategoryType.Expense, monthlyLimit: 2000m);
            var transaction = CreateTransaction(accountId: 1, categoryId: 20, amount: 350m);

            accountRepoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(account);
            categoryRepoMock.Setup(r => r.GetByIdAsync(20)).ReturnsAsync(category);

            // Act
            await service.CreateAsync(transaction);

            // Assert
            Assert.Equal(0m, account.Balance);
        }
    }
}
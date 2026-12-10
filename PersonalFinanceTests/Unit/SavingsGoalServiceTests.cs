using Moq;
using PersonalFinance.Web.Models;
using PersonalFinance.Web.Models.Enums;
using PersonalFinance.Web.Repositories.Interfaces;
using PersonalFinance.Web.Services;
using PersonalFinance.Web.Services.Exceptions;

namespace PersonalFinanceTests.Unit
{
    public class SavingsGoalServiceTests
    {
        private static (
            SavingsGoalService Service,
            Mock<ISavingsGoalRepository> GoalRepoMock,
            Mock<IAccountRepository> AccountRepoMock) CreateSut()
        {
            var goalRepoMock = new Mock<ISavingsGoalRepository>();
            var accountRepoMock = new Mock<IAccountRepository>();

            var service = new SavingsGoalService(
                goalRepoMock.Object,
                accountRepoMock.Object);

            return (service, goalRepoMock, accountRepoMock);
        }

        private static Account CreateAccount(int id = 1, decimal balance = 5000m, bool isArchived = false)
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

        private static SavingsGoal CreateGoal(
            int id = 1,
            string name = "New Laptop",
            decimal targetAmount = 2000m,
            decimal currentAmount = 500m,
            int accountId = 1)
        {
            return new SavingsGoal
            {
                Id = id,
                Name = name,
                TargetAmount = targetAmount,
                CurrentAmount = currentAmount,
                AccountId = accountId
            };
        }

        /// <summary>
        /// Перевіряє успішне створення валідної цілі заощаджень та обрізання пробілів у назві.
        /// </summary>
        [Fact]
        public async Task CreateAsync_ValidGoal_TrimsNameAndCallsRepositoryAddOnce()
        {
            // Arrange
            var (service, goalRepoMock, accountRepoMock) = CreateSut();
            var account = CreateAccount(id: 1, balance: 5000m);
            var goal = CreateGoal(name: "  Vacation  ", targetAmount: 3000m, currentAmount: 0m, accountId: 1);

            goalRepoMock.Setup(r => r.ExistsByNameAsync("Vacation", null)).ReturnsAsync(false);
            accountRepoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(account);

            // Act
            var created = await service.CreateAsync(goal);

            // Assert
            Assert.Equal("Vacation", created.Name);
            goalRepoMock.Verify(r => r.AddAsync(goal), Times.Once);
        }

        /// <summary>
        /// Перевіряє заборону створення цілі з нульовою або від'ємною цільовою сумою.
        /// </summary>
        [Theory]
        [InlineData(0)]
        [InlineData(-100)]
        public async Task CreateAsync_NonPositiveTargetAmount_ThrowsBusinessRuleException(int invalidTarget)
        {
            // Arrange
            var (service, _, _) = CreateSut();
            var goal = CreateGoal(targetAmount: invalidTarget);

            // Act & Assert
            await Assert.ThrowsAsync<BusinessRuleException>(() => service.CreateAsync(goal));
        }

        /// <summary>
        /// Перевіряє заборону створення цілі з дубльованою назвою.
        /// </summary>
        [Fact]
        public async Task CreateAsync_DuplicateGoalName_ThrowsBusinessRuleException()
        {
            // Arrange
            var (service, goalRepoMock, _) = CreateSut();
            var goal = CreateGoal(name: "New Laptop");
            goalRepoMock.Setup(r => r.ExistsByNameAsync("New Laptop", null)).ReturnsAsync(true);

            // Act & Assert
            await Assert.ThrowsAsync<BusinessRuleException>(() => service.CreateAsync(goal));
        }

        /// <summary>
        /// Перевіряє заборону прив'язки цілі заощаджень до архівного рахунку.
        /// </summary>
        [Fact]
        public async Task CreateAsync_ArchivedAccount_ThrowsBusinessRuleException()
        {
            // Arrange
            var (service, goalRepoMock, accountRepoMock) = CreateSut();
            var archivedAccount = CreateAccount(id: 1, isArchived: true);
            var goal = CreateGoal(accountId: 1);

            goalRepoMock.Setup(r => r.ExistsByNameAsync(goal.Name, null)).ReturnsAsync(false);
            accountRepoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(archivedAccount);

            // Act & Assert
            await Assert.ThrowsAsync<BusinessRuleException>(() => service.CreateAsync(goal));
        }

        /// <summary>
        /// Перевіряє поповнення цілі рівно до 100% досягнення цільової суми.
        /// </summary>
        [Fact]
        public async Task ContributeAsync_ExactRemainingAmount_CompletesGoalAndUpdatesBalance()
        {
            // Arrange
            var (service, goalRepoMock, accountRepoMock) = CreateSut();
            var account = CreateAccount(id: 1, balance: 2000m);
            var goal = CreateGoal(id: 10, targetAmount: 2000m, currentAmount: 1500m, accountId: 1);

            goalRepoMock.Setup(r => r.GetByIdAsync(10)).ReturnsAsync(goal);
            accountRepoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(account);

            // Act
            await service.ContributeAsync(10, 500m);

            // Assert
            Assert.Equal(2000m, goal.CurrentAmount);
            Assert.True(goal.IsCompleted);
            Assert.Equal(100m, goal.ProgressPercentage);
            Assert.Equal(1500m, account.Balance);
        }

        /// <summary>
        /// Перевіряє поповнення цілі на весь доступний залишок обраного рахунку.
        /// </summary>
        [Fact]
        public async Task ContributeAsync_ExactAccountBalance_SetsAccountBalanceToZero()
        {
            // Arrange
            var (service, goalRepoMock, accountRepoMock) = CreateSut();
            var account = CreateAccount(id: 1, balance: 400m);
            var goal = CreateGoal(id: 10, targetAmount: 2000m, currentAmount: 100m, accountId: 1);

            goalRepoMock.Setup(r => r.GetByIdAsync(10)).ReturnsAsync(goal);
            accountRepoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(account);

            // Act
            await service.ContributeAsync(10, 400m);

            // Assert
            Assert.Equal(0m, account.Balance);
            Assert.Equal(500m, goal.CurrentAmount);
        }

        /// <summary>
        /// Перевіряє заборону поповнення цілі понад залишок до targetAmount.
        /// </summary>
        [Fact]
        public async Task ContributeAsync_AmountExceedingRemainingTarget_ThrowsBusinessRuleException()
        {
            // Arrange
            var (service, goalRepoMock, accountRepoMock) = CreateSut();
            var account = CreateAccount(id: 1, balance: 5000m);
            var goal = CreateGoal(id: 10, targetAmount: 2000m, currentAmount: 1800m, accountId: 1);

            goalRepoMock.Setup(r => r.GetByIdAsync(10)).ReturnsAsync(goal);
            accountRepoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(account);

            // Act & Assert
            await Assert.ThrowsAsync<BusinessRuleException>(() => service.ContributeAsync(10, 200.01m));
        }

        /// <summary>
        /// Перевіряє заборону поповнення цілі на суму, що перевищує баланс рахунку.
        /// </summary>
        [Fact]
        public async Task ContributeAsync_AmountExceedingAccountBalance_ThrowsBusinessRuleException()
        {
            // Arrange
            var (service, goalRepoMock, accountRepoMock) = CreateSut();
            var account = CreateAccount(id: 1, balance: 150m);
            var goal = CreateGoal(id: 10, targetAmount: 2000m, currentAmount: 500m, accountId: 1);

            goalRepoMock.Setup(r => r.GetByIdAsync(10)).ReturnsAsync(goal);
            accountRepoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(account);

            // Act & Assert
            await Assert.ThrowsAsync<BusinessRuleException>(() => service.ContributeAsync(10, 150.01m));
        }

        /// <summary>
        /// Перевіряє заборону поповнення з нульовою або від'ємною сумою.
        /// </summary>
        [Theory]
        [InlineData(0)]
        [InlineData(-50)]
        public async Task ContributeAsync_NonPositiveAmount_ThrowsBusinessRuleException(int invalidAmount)
        {
            // Arrange
            var (service, _, _) = CreateSut();

            // Act & Assert
            await Assert.ThrowsAsync<BusinessRuleException>(() => service.ContributeAsync(10, invalidAmount));
        }

        /// <summary>
        /// Перевіряє успішне видалення існуючої цілі заощаджень.
        /// </summary>
        [Fact]
        public async Task DeleteAsync_ExistingGoal_CallsRepositoryDeleteOnce()
        {
            // Arrange
            var (service, goalRepoMock, _) = CreateSut();
            var existing = CreateGoal(id: 7);
            goalRepoMock.Setup(r => r.GetByIdAsync(7)).ReturnsAsync(existing);

            // Act
            await service.DeleteAsync(7);

            // Assert
            goalRepoMock.Verify(r => r.DeleteAsync(existing), Times.Once);
        }
    }
}
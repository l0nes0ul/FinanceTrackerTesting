using Moq;
using PersonalFinance.Web.Models;
using PersonalFinance.Web.Models.Enums;
using PersonalFinance.Web.Repositories.Interfaces;
using PersonalFinance.Web.Services;
using PersonalFinance.Web.Services.Exceptions;

namespace PersonalFinanceTests.Unit
{
    public class AccountServiceTests
    {
        private static (AccountService Service, Mock<IAccountRepository> RepositoryMock) CreateSut()
        {
            var repositoryMock = new Mock<IAccountRepository>();
            var service = new AccountService(repositoryMock.Object);
            return (service, repositoryMock);
        }

        private static Account CreateAccount(
            int id = 1,
            string name = "Main Card",
            AccountType type = AccountType.Card,
            decimal balance = 1000m,
            bool isArchived = false)
        {
            return new Account
            {
                Id = id,
                Name = name,
                Type = type,
                Balance = balance,
                IsArchived = isArchived
            };
        }

        /// <summary>
        /// Перевіряє, що валідний рахунок зберігається в репозиторії.
        /// </summary>
        [Fact]
        public async Task CreateAsync_ValidAccount_CallsRepositoryAddOnce()
        {
            // Arrange
            var (service, repositoryMock) = CreateSut();
            var account = CreateAccount(name: "Travel Card", balance: 500m);
            repositoryMock
                .Setup(r => r.ExistsByNameAsync("Travel Card", null))
                .ReturnsAsync(false);

            // Act
            await service.CreateAsync(account);

            // Assert
            repositoryMock.Verify(r => r.AddAsync(account), Times.Once);
        }

        /// <summary>
        /// Перевіряє, що пробіли на краях назви рахунку обрізаються перед збереженням.
        /// </summary>
        [Fact]
        public async Task CreateAsync_NameWithSurroundingSpaces_TrimsAccountName()
        {
            // Arrange
            var (service, repositoryMock) = CreateSut();
            var account = CreateAccount(name: "  Reserve Cash  ", balance: 250m);
            repositoryMock
                .Setup(r => r.ExistsByNameAsync("Reserve Cash", null))
                .ReturnsAsync(false);

            // Act
            var created = await service.CreateAsync(account);

            // Assert
            Assert.Equal("Reserve Cash", created.Name);
        }

        /// <summary>
        /// Перевіряє, що новостворений рахунок завжди активний, а не архівований.
        /// </summary>
        [Fact]
        public async Task CreateAsync_ValidAccount_SetsIsArchivedToFalse()
        {
            // Arrange
            var (service, repositoryMock) = CreateSut();
            var account = CreateAccount(name: "Daily Wallet", isArchived: true);
            repositoryMock
                .Setup(r => r.ExistsByNameAsync("Daily Wallet", null))
                .ReturnsAsync(false);

            // Act
            var created = await service.CreateAsync(account);

            // Assert
            Assert.False(created.IsArchived);
        }

        /// <summary>
        /// Перевіряє заборону створення рахунку з порожньою назвою.
        /// </summary>
        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        public async Task CreateAsync_EmptyOrWhitespaceName_ThrowsBusinessRuleException(string invalidName)
        {
            // Arrange
            var (service, _) = CreateSut();
            var account = CreateAccount(name: invalidName);

            // Act & Assert
            await Assert.ThrowsAsync<BusinessRuleException>(() => service.CreateAsync(account));
        }

        /// <summary>
        /// Перевіряє заборону створення рахунку з від'ємним початковим балансом.
        /// </summary>
        [Fact]
        public async Task CreateAsync_NegativeInitialBalance_ThrowsBusinessRuleException()
        {
            // Arrange
            var (service, _) = CreateSut();
            var account = CreateAccount(name: "Credit Card", balance: -50m);

            // Act & Assert
            await Assert.ThrowsAsync<BusinessRuleException>(() => service.CreateAsync(account));
        }

        /// <summary>
        /// Перевіряє заборону створення рахунку з дубльованою назвою.
        /// </summary>
        [Fact]
        public async Task CreateAsync_DuplicateAccountName_ThrowsBusinessRuleException()
        {
            // Arrange
            var (service, repositoryMock) = CreateSut();
            var account = CreateAccount(name: "Main Card");
            repositoryMock
                .Setup(r => r.ExistsByNameAsync("Main Card", null))
                .ReturnsAsync(true);

            // Act & Assert
            await Assert.ThrowsAsync<BusinessRuleException>(() => service.CreateAsync(account));
        }

        /// <summary>
        /// Перевіряє, що оновлення рахунку зберігає змінену назву.
        /// </summary>
        [Fact]
        public async Task UpdateAsync_ValidAccount_UpdatesExistingAccountName()
        {
            // Arrange
            var (service, repositoryMock) = CreateSut();
            var existing = CreateAccount(id: 5, name: "Old Card", balance: 1500m);
            var updated = CreateAccount(id: 5, name: "New Card", type: AccountType.Savings, balance: 9999m);
            repositoryMock.Setup(r => r.GetByIdAsync(5)).ReturnsAsync(existing);
            repositoryMock.Setup(r => r.ExistsByNameAsync("New Card", 5)).ReturnsAsync(false);

            // Act
            await service.UpdateAsync(updated);

            // Assert
            Assert.Equal("New Card", existing.Name);
        }

        /// <summary>
        /// Перевіряє, що редагування рахунку не перезаписує його баланс напряму.
        /// </summary>
        [Fact]
        public async Task UpdateAsync_ValidAccount_PreservesOriginalBalance()
        {
            // Arrange
            var (service, repositoryMock) = CreateSut();
            var existing = CreateAccount(id: 5, name: "Old Card", balance: 1500m);
            var updated = CreateAccount(id: 5, name: "New Card", balance: 9999m);
            repositoryMock.Setup(r => r.GetByIdAsync(5)).ReturnsAsync(existing);
            repositoryMock.Setup(r => r.ExistsByNameAsync("New Card", 5)).ReturnsAsync(false);

            // Act
            await service.UpdateAsync(updated);

            // Assert
            Assert.Equal(1500m, existing.Balance);
        }

        /// <summary>
        /// Перевіряє помилку при спробі оновити неіснуючий рахунок.
        /// </summary>
        [Fact]
        public async Task UpdateAsync_NonExistentAccount_ThrowsKeyNotFoundException()
        {
            // Arrange
            var (service, repositoryMock) = CreateSut();
            var updated = CreateAccount(id: 99, name: "Ghost Card");
            repositoryMock.Setup(r => r.GetByIdAsync(99)).ReturnsAsync((Account?)null);

            // Act & Assert
            await Assert.ThrowsAsync<KeyNotFoundException>(() => service.UpdateAsync(updated));
        }

        /// <summary>
        /// Перевіряє заборону перейменування рахунку на вже зайняту назву.
        /// </summary>
        [Fact]
        public async Task UpdateAsync_DuplicateAccountName_ThrowsBusinessRuleException()
        {
            // Arrange
            var (service, repositoryMock) = CreateSut();
            var existing = CreateAccount(id: 2, name: "Cash Wallet");
            var updated = CreateAccount(id: 2, name: "Main Card");
            repositoryMock.Setup(r => r.GetByIdAsync(2)).ReturnsAsync(existing);
            repositoryMock.Setup(r => r.ExistsByNameAsync("Main Card", 2)).ReturnsAsync(true);

            // Act & Assert
            await Assert.ThrowsAsync<BusinessRuleException>(() => service.UpdateAsync(updated));
        }

        /// <summary>
        /// Перевіряє переведення активного рахунку в архів.
        /// </summary>
        [Fact]
        public async Task ToggleArchiveAsync_ActiveAccount_MarksAccountAsArchived()
        {
            // Arrange
            var (service, repositoryMock) = CreateSut();
            var existing = CreateAccount(id: 3, isArchived: false);
            repositoryMock.Setup(r => r.GetByIdAsync(3)).ReturnsAsync(existing);

            // Act
            await service.ToggleArchiveAsync(3);

            // Assert
            Assert.True(existing.IsArchived);
        }

        /// <summary>
        /// Перевіряє відновлення архівованого рахунку.
        /// </summary>
        [Fact]
        public async Task ToggleArchiveAsync_ArchivedAccount_RestoresAccountToActive()
        {
            // Arrange
            var (service, repositoryMock) = CreateSut();
            var existing = CreateAccount(id: 3, isArchived: true);
            repositoryMock.Setup(r => r.GetByIdAsync(3)).ReturnsAsync(existing);

            // Act
            await service.ToggleArchiveAsync(3);

            // Assert
            Assert.False(existing.IsArchived);
        }

        /// <summary>
        /// Перевіряє успішне видалення рахунку без пов'язаних транзакцій.
        /// </summary>
        [Fact]
        public async Task DeleteAsync_AccountWithoutTransactions_CallsRepositoryDeleteOnce()
        {
            // Arrange
            var (service, repositoryMock) = CreateSut();
            var existing = CreateAccount(id: 4);
            repositoryMock.Setup(r => r.GetByIdAsync(4)).ReturnsAsync(existing);
            repositoryMock.Setup(r => r.HasTransactionsAsync(4)).ReturnsAsync(false);

            // Act
            await service.DeleteAsync(4);

            // Assert
            repositoryMock.Verify(r => r.DeleteAsync(existing), Times.Once);
        }

        /// <summary>
        /// Перевіряє заборону видалення рахунку, який має транзакції.
        /// </summary>
        [Fact]
        public async Task DeleteAsync_AccountWithTransactions_ThrowsBusinessRuleException()
        {
            // Arrange
            var (service, repositoryMock) = CreateSut();
            var existing = CreateAccount(id: 4);
            repositoryMock.Setup(r => r.GetByIdAsync(4)).ReturnsAsync(existing);
            repositoryMock.Setup(r => r.HasTransactionsAsync(4)).ReturnsAsync(true);

            // Act & Assert
            await Assert.ThrowsAsync<BusinessRuleException>(() => service.DeleteAsync(4));
        }

        /// <summary>
        /// Перевіряє списання коштів з рахунку відправника під час переказу.
        /// </summary>
        [Fact]
        public async Task TransferAsync_ValidTransfer_DeductsAmountFromSourceAccount()
        {
            // Arrange
            var (service, repositoryMock) = CreateSut();
            var source = CreateAccount(id: 1, name: "Main Card", balance: 1000m);
            var destination = CreateAccount(id: 2, name: "Savings", balance: 500m);
            repositoryMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(source);
            repositoryMock.Setup(r => r.GetByIdAsync(2)).ReturnsAsync(destination);

            // Act
            await service.TransferAsync(1, 2, 300m);

            // Assert
            Assert.Equal(700m, source.Balance);
        }

        /// <summary>
        /// Перевіряє зарахування коштів на рахунок отримувача під час переказу.
        /// </summary>
        [Fact]
        public async Task TransferAsync_ValidTransfer_AddsAmountToDestinationAccount()
        {
            // Arrange
            var (service, repositoryMock) = CreateSut();
            var source = CreateAccount(id: 1, name: "Main Card", balance: 1000m);
            var destination = CreateAccount(id: 2, name: "Savings", balance: 500m);
            repositoryMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(source);
            repositoryMock.Setup(r => r.GetByIdAsync(2)).ReturnsAsync(destination);

            // Act
            await service.TransferAsync(1, 2, 300m);

            // Assert
            Assert.Equal(800m, destination.Balance);
        }

        /// <summary>
        /// Перевіряє заборону переказу з нульовою або від'ємною сумою.
        /// </summary>
        [Theory]
        [InlineData(0)]
        [InlineData(-100)]
        public async Task TransferAsync_NonPositiveAmount_ThrowsBusinessRuleException(int invalidAmount)
        {
            // Arrange
            var (service, _) = CreateSut();

            // Act & Assert
            await Assert.ThrowsAsync<BusinessRuleException>(() => service.TransferAsync(1, 2, invalidAmount));
        }

        /// <summary>
        /// Перевіряє заборону переказу на той самий рахунок.
        /// </summary>
        [Fact]
        public async Task TransferAsync_SameSourceAndDestination_ThrowsBusinessRuleException()
        {
            // Arrange
            var (service, _) = CreateSut();

            // Act & Assert
            await Assert.ThrowsAsync<BusinessRuleException>(() => service.TransferAsync(1, 1, 100m));
        }

        /// <summary>
        /// Перевіряє заборону переказу за недостатньої кількості коштів.
        /// </summary>
        [Fact]
        public async Task TransferAsync_InsufficientFunds_ThrowsBusinessRuleException()
        {
            // Arrange
            var (service, repositoryMock) = CreateSut();
            var source = CreateAccount(id: 1, balance: 200m);
            var destination = CreateAccount(id: 2, balance: 500m);
            repositoryMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(source);
            repositoryMock.Setup(r => r.GetByIdAsync(2)).ReturnsAsync(destination);

            // Act & Assert
            await Assert.ThrowsAsync<BusinessRuleException>(() => service.TransferAsync(1, 2, 250m));
        }

        /// <summary>
        /// Перевіряє заборону переказу за участю архівованого рахунку.
        /// </summary>
        [Fact]
        public async Task TransferAsync_ArchivedDestinationAccount_ThrowsBusinessRuleException()
        {
            // Arrange
            var (service, repositoryMock) = CreateSut();
            var source = CreateAccount(id: 1, balance: 1000m, isArchived: false);
            var destination = CreateAccount(id: 2, balance: 500m, isArchived: true);
            repositoryMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(source);
            repositoryMock.Setup(r => r.GetByIdAsync(2)).ReturnsAsync(destination);

            // Act & Assert
            await Assert.ThrowsAsync<BusinessRuleException>(() => service.TransferAsync(1, 2, 100m));
        }
    }
}
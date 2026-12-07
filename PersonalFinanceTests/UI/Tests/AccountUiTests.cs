using PersonalFinanceTests.UI.Infrastructure;
using PersonalFinanceTests.UI.Pages;

namespace PersonalFinanceTests.UI.Tests
{
    [Collection("UiTests")]
    public class AccountUiTests : UiTestBase
    {
        public AccountUiTests(AppServerFixture server) : base(server)
        {
        }

        /// <summary>
        /// Перевіряє комплексний сценарій життєвого циклу рахунку: створення, редагування, архівування, відновлення та видалення.
        /// </summary>
        [Fact]
        public void AccountLifecycle_CreateEditArchiveRestoreAndDelete_UpdatesUiStateCorrectly()
        {
            // Arrange
            var accountsPage = new AccountsPage(Driver, BaseUrl);
            var originalName = $"Travel Card {UniqueSuffix()}";
            var renamedName = $"Vacation Vault {UniqueSuffix()}";

            // Act 1
            accountsPage.Open();
            accountsPage.OpenCreateForm();
            accountsPage.SubmitCreateAccount(originalName, "Bank Card", 1250.50m);

            // Assert 1
            Assert.Contains("created successfully", accountsPage.GetSuccessAlert());
            Assert.True(accountsPage.HasAccount(originalName));
            Assert.Equal("$1,250.50", accountsPage.GetAccountBalance(originalName));
            Assert.Equal("Active", accountsPage.GetAccountStatus(originalName));

            // Act 2
            accountsPage.OpenEditForm(originalName);
            accountsPage.SubmitEditAccount(renamedName, "Savings");

            // Assert 2
            Assert.True(accountsPage.HasAccount(renamedName));
            Assert.False(accountsPage.HasAccount(originalName));
            Assert.Equal("Savings", accountsPage.GetAccountType(renamedName));
            Assert.Equal("$1,250.50", accountsPage.GetAccountBalance(renamedName));

            // Act & Assert 3
            accountsPage.ToggleArchive(renamedName);
            Assert.Equal("Archived", accountsPage.GetAccountStatus(renamedName));

            accountsPage.ToggleArchive(renamedName);
            Assert.Equal("Active", accountsPage.GetAccountStatus(renamedName));

            // Act 4
            accountsPage.DeleteAccount(renamedName);

            // Assert 4
            Assert.Contains("deleted successfully", accountsPage.GetSuccessAlert());
            Assert.False(accountsPage.HasAccount(renamedName));
        }

        /// <summary>
        /// Перевіряє відображення помилки при спробі створити рахунок із дубльованою назвою.
        /// </summary>
        [Fact]
        public void CreateAccount_DuplicateName_DisplaysValidationError()
        {
            // Arrange
            var accountsPage = new AccountsPage(Driver, BaseUrl);
            accountsPage.Open();
            accountsPage.OpenCreateForm();

            // Act
            accountsPage.SubmitCreateAccount("Main Card", "Bank Card", 500m);

            // Assert
            Assert.Contains("already exists", accountsPage.GetValidationSummaryText());
        }

        /// <summary>
        /// Перевіряє заборону створення рахунку з від'ємним початковим балансом.
        /// </summary>
        [Fact]
        public void CreateAccount_NegativeInitialBalance_DisplaysValidationError()
        {
            // Arrange
            var accountsPage = new AccountsPage(Driver, BaseUrl);
            accountsPage.Open();
            accountsPage.OpenCreateForm();

            // Act
            accountsPage.SubmitCreateAccount($"Negative {UniqueSuffix()}", "Cash", -200m);

            // Assert
            Assert.Contains("cannot be negative", accountsPage.GetValidationSummaryText());
        }

        /// <summary>
        /// Перевіряє захист від видалення рахунку, до якого прив'язані транзакції.
        /// </summary>
        [Fact]
        public void DeleteAccount_AccountWithTransactions_DisplaysErrorAlertAndPreservesAccount()
        {
            // Arrange
            var accountsPage = new AccountsPage(Driver, BaseUrl);
            accountsPage.Open();

            // Act
            accountsPage.DeleteAccount("Main Card");

            // Assert
            Assert.Contains("Cannot delete an account", accountsPage.GetErrorAlert());
            Assert.True(accountsPage.HasAccount("Main Card"));
        }

        /// <summary>
        /// Перевіряє комплексний сценарій переказу коштів між двома новоствореними рахунками з перевіркою перерахунку обох балансів.
        /// </summary>
        [Fact]
        public void TransferFunds_ValidAmountBetweenTwoAccounts_UpdatesBothBalances()
        {
            // Arrange
            var accountsPage = new AccountsPage(Driver, BaseUrl);
            var sourceName = $"Source {UniqueSuffix()}";
            var destinationName = $"Target {UniqueSuffix()}";

            accountsPage.Open();
            accountsPage.OpenCreateForm();
            accountsPage.SubmitCreateAccount(sourceName, "Bank Card", 1000m);

            accountsPage.OpenCreateForm();
            accountsPage.SubmitCreateAccount(destinationName, "Savings", 250m);

            // Act
            accountsPage.OpenTransferForm();
            accountsPage.SubmitTransfer(sourceName, destinationName, 350m);

            // Assert
            Assert.Contains("Transferred $350.00 successfully", accountsPage.GetSuccessAlert());
            Assert.Equal("$650.00", accountsPage.GetAccountBalance(sourceName));
            Assert.Equal("$600.00", accountsPage.GetAccountBalance(destinationName));
        }

        /// <summary>
        /// Перевіряє заборону переказу на той самий рахунок.
        /// </summary>
        [Fact]
        public void TransferFunds_SameSourceAndDestinationAccount_DisplaysValidationError()
        {
            // Arrange
            var accountsPage = new AccountsPage(Driver, BaseUrl);
            accountsPage.Open();
            accountsPage.OpenTransferForm();

            // Act
            accountsPage.SubmitTransfer("Main Card", "Main Card", 100m);

            // Assert
            Assert.Contains("must be different", accountsPage.GetValidationSummaryText());
        }

        /// <summary>
        /// Перевіряє заборону переказу суми, що перевищує баланс рахунку-відправника.
        /// </summary>
        [Fact]
        public void TransferFunds_InsufficientFunds_DisplaysValidationError()
        {
            // Arrange
            var accountsPage = new AccountsPage(Driver, BaseUrl);
            accountsPage.Open();
            accountsPage.OpenTransferForm();

            // Act
            accountsPage.SubmitTransfer("Cash Wallet", "Main Card", 999999m);

            // Assert
            Assert.Contains("Insufficient funds", accountsPage.GetValidationSummaryText());
        }
    }
}
using PersonalFinanceTests.UI.Infrastructure;
using PersonalFinanceTests.UI.Pages;

namespace PersonalFinanceTests.UI.Tests
{
    [Collection("UiTests")]
    public class TransactionEndToEndUiTests : UiTestBase
    {
        public TransactionEndToEndUiTests(AppServerFixture server) : base(server)
        {
        }

        /// <summary>
        /// Наскрізний EndToEnd сценарій: створення рахунку та категорії з лімітом, додавання витрати з перевищенням ліміту,
        /// перевірка попередження, перерахунку балансу та індикатора на дашборді.
        /// </summary>
        [Fact]
        public void CreateExpense_ExceedingMonthlyLimit_ShowsWarningUpdatesBalanceAndMarksDashboardExceeded()
        {
            // Arrange
            var suffix = UniqueSuffix();
            var accountName = $"Budget Card {suffix}";
            var categoryName = $"Coffee {suffix}";
            var description = $"Espresso beans {suffix}";

            var accountsPage = new AccountsPage(Driver, BaseUrl);
            var categoriesPage = new CategoriesPage(Driver, BaseUrl);
            var transactionsPage = new TransactionsPage(Driver, BaseUrl);
            var dashboardPage = new DashboardPage(Driver, BaseUrl);

            accountsPage.Open();
            accountsPage.OpenCreateForm();
            accountsPage.SubmitCreateAccount(accountName, "Bank Card", 2000m);

            categoriesPage.Open();
            categoriesPage.OpenCreateForm();
            categoriesPage.SubmitCategoryForm(categoryName, "Expense", 500m);

            // Act
            transactionsPage.Open();
            transactionsPage.OpenCreateForm();
            transactionsPage.SubmitTransactionForm(accountName, categoryName, 650m, DateTime.Today, description);

            // Assert 1: Успішне збереження та попередження про перевищення бюджету
            Assert.Contains("recorded successfully", transactionsPage.GetSuccessAlert());
            Assert.Contains("Monthly budget limit", transactionsPage.GetWarningAlert());
            Assert.True(transactionsPage.HasTransactionWithDescription(description));

            // Assert 2: Баланс рахунку автоматично зменшився
            accountsPage.Open();
            Assert.Equal("$1,350.00", accountsPage.GetAccountBalance(accountName));

            // Assert 3: На дашборді з'явилося Exceeded для цієї категорії
            dashboardPage.Open();
            Assert.True(dashboardPage.IsBudgetExceededBadgeVisible(categoryName));
        }

        /// <summary>
        /// Комплексний EndToEnd сценарій: створення, редагування суми та видалення витрати з перевіркою перерахунку балансу на кожному кроці.
        /// </summary>
        [Fact]
        public void TransactionLifecycle_CreateEditAndDeleteExpense_RecalculatesAccountBalanceAtEachStep()
        {
            // Arrange
            var suffix = UniqueSuffix();
            var accountName = $"Recalc Card {suffix}";
            var description = $"Taxi ride {suffix}";

            var accountsPage = new AccountsPage(Driver, BaseUrl);
            var transactionsPage = new TransactionsPage(Driver, BaseUrl);

            accountsPage.Open();
            accountsPage.OpenCreateForm();
            accountsPage.SubmitCreateAccount(accountName, "Bank Card", 1000m);

            // Act 1
            transactionsPage.Open();
            transactionsPage.OpenCreateForm();
            transactionsPage.SubmitTransactionForm(accountName, "Transport", 200m, DateTime.Today, description);

            accountsPage.Open();
            Assert.Equal("$800.00", accountsPage.GetAccountBalance(accountName));

            // Act 2
            transactionsPage.Open();
            transactionsPage.OpenEditFormByDescription(description);
            transactionsPage.SubmitTransactionForm(accountName, "Transport", 350m, DateTime.Today, description);

            accountsPage.Open();
            Assert.Equal("$650.00", accountsPage.GetAccountBalance(accountName));

            // Act 3
            transactionsPage.Open();
            transactionsPage.DeleteByDescription(description);
            Assert.False(transactionsPage.HasTransactionWithDescription(description));

            accountsPage.Open();
            Assert.Equal("$1,000.00", accountsPage.GetAccountBalance(accountName));
        }

        /// <summary>
        /// Комплексний тест комбінованої фільтрації та пошуку транзакцій із перевіркою підсумків і скидання фільтра.
        /// </summary>
        [Fact]
        public void FilterTransactions_ByKeywordAndType_FiltersTableAndCalculatesTotals()
        {
            // Arrange
            var keyword = $"FilterTag{UniqueSuffix()}";
            var incomeDesc = $"{keyword} client bonus";
            var expenseDesc = $"{keyword} office snacks";

            var transactionsPage = new TransactionsPage(Driver, BaseUrl);
            transactionsPage.Open();

            transactionsPage.OpenCreateForm();
            transactionsPage.SubmitTransactionForm("Main Card", "Freelance", 900m, DateTime.Today, incomeDesc);

            transactionsPage.OpenCreateForm();
            transactionsPage.SubmitTransactionForm("Main Card", "Groceries", 150m, DateTime.Today, expenseDesc);

            // Act 1: Пошук за унікальним ключовим словом
            transactionsPage.ApplyFilter(searchTerm: keyword);

            // Assert 1
            Assert.Equal(2, transactionsPage.GetFilteredCount());
            Assert.Equal("$900.00", transactionsPage.GetFilteredIncomeText());
            Assert.Equal("$150.00", transactionsPage.GetFilteredExpenseText());

            // Act 2: Уточнюємо фільтр за типом Expense
            transactionsPage.ApplyFilter(typeText: "Expense");

            // Assert 2
            Assert.Equal(1, transactionsPage.GetFilteredCount());
            Assert.True(transactionsPage.HasTransactionWithDescription(expenseDesc));
            Assert.False(transactionsPage.HasTransactionWithDescription(incomeDesc));

            // Act 3: Скидаємо фільтр
            transactionsPage.ResetFilter();
            Assert.True(transactionsPage.GetFilteredCount() >= 2);
        }

        /// <summary>
        /// Перевіряє заборону витрати, яка перевищує баланс обраного рахунку.
        /// </summary>
        [Fact]
        public void CreateTransaction_ExpenseExceedingAccountBalance_DisplaysValidationError()
        {
            // Arrange
            var transactionsPage = new TransactionsPage(Driver, BaseUrl);
            transactionsPage.Open();
            transactionsPage.OpenCreateForm();

            // Act
            transactionsPage.SubmitTransactionForm("Cash Wallet", "Groceries", 500000m, DateTime.Today, "Too expensive");

            // Assert
            Assert.Contains("Insufficient funds", transactionsPage.GetValidationSummaryText());
        }

        /// <summary>
        /// Негативний тест: перевіряє заборону створення транзакції з датою у майбутньому.
        /// </summary>
        [Fact]
        public void CreateTransaction_FutureDate_DisplaysValidationError()
        {
            // Arrange
            var transactionsPage = new TransactionsPage(Driver, BaseUrl);
            transactionsPage.Open();
            transactionsPage.OpenCreateForm();

            // Act
            transactionsPage.SubmitTransactionForm("Main Card", "Groceries", 100m, DateTime.Today.AddDays(3), "Future purchase");

            // Assert
            Assert.Contains("cannot be in the future", transactionsPage.GetValidationSummaryText());
        }
    }
}
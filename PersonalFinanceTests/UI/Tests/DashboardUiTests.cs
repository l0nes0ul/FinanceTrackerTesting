using PersonalFinanceTests.UI.Infrastructure;
using PersonalFinanceTests.UI.Pages;

namespace PersonalFinanceTests.UI.Tests
{
    [Collection("UiTests")]
    public class DashboardUiTests : UiTestBase
    {
        public DashboardUiTests(AppServerFixture server) : base(server)
        {
        }

        /// <summary>
        /// Перевіряє відображення ключових фінансових показників, таблиці останніх операцій та бейджа перевищення ліміту на дашборді.
        /// </summary>
        [Fact]
        public void Dashboard_InitialLoad_DisplaysSummaryKpisAndExceededBudgetIndicator()
        {
            // Arrange
            var dashboardPage = new DashboardPage(Driver, BaseUrl);

            // Act
            dashboardPage.Open();

            // Assert
            Assert.Equal("Financial Dashboard", dashboardPage.GetPageTitle());
            Assert.StartsWith("$", dashboardPage.GetTotalBalanceText());
            Assert.True(dashboardPage.GetRecentTransactionsCount() > 0);
            Assert.True(dashboardPage.IsBudgetExceededBadgeVisible("Entertainment"));
        }

        /// <summary>
        /// Перевіряє навігацію через головне меню між усіма основними розділами застосунку.
        /// </summary>
        [Fact]
        public void NavigationMenu_ClickAllLinks_OpensCorrespondingPages()
        {
            // Arrange
            var dashboardPage = new DashboardPage(Driver, BaseUrl);
            dashboardPage.Open();

            // Act & Assert
            dashboardPage.NavigateViaMenu("nav-accounts");
            Assert.Equal("Accounts", dashboardPage.GetPageTitle());

            dashboardPage.NavigateViaMenu("nav-categories");
            Assert.Equal("Categories", dashboardPage.GetPageTitle());

            dashboardPage.NavigateViaMenu("nav-transactions");
            Assert.Equal("Transactions", dashboardPage.GetPageTitle());

            dashboardPage.NavigateViaMenu("nav-transfer");
            Assert.Equal("Transfer Between Accounts", dashboardPage.GetPageTitle());

            dashboardPage.NavigateViaMenu("nav-dashboard");
            Assert.Equal("Financial Dashboard", dashboardPage.GetPageTitle());
        }
    }
}
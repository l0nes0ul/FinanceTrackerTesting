using OpenQA.Selenium;

namespace PersonalFinanceTests.UI.Pages
{
    public class DashboardPage : BasePage
    {
        public DashboardPage(IWebDriver driver, string baseUrl) : base(driver, baseUrl)
        {
        }

        public DashboardPage Open()
        {
            Driver.Navigate().GoToUrl(BaseUrl);
            WaitForVisible(ByTestId("kpi-total-balance"));
            return this;
        }

        public string GetTotalBalanceText() => WaitForVisible(ByTestId("kpi-total-balance")).Text.Trim();

        public string GetMonthlyIncomeText() => WaitForVisible(ByTestId("kpi-monthly-income")).Text.Trim();

        public string GetMonthlyExpenseText() => WaitForVisible(ByTestId("kpi-monthly-expense")).Text.Trim();

        public string GetMonthlyNetText() => WaitForVisible(ByTestId("kpi-monthly-net")).Text.Trim();

        public int GetRecentTransactionsCount()
        {
            var table = WaitForVisible(ByTestId("recent-transactions-table"));
            return table.FindElements(By.CssSelector("tbody tr")).Count;
        }

        public bool IsBudgetExceededBadgeVisible(string categoryName)
        {
            var slug = categoryName.ToLowerInvariant().Replace(" ", "-");
            var budgetItem = Driver.FindElements(ByTestId($"budget-item-{slug}")).FirstOrDefault();
            if (budgetItem is null)
            {
                return false;
            }

            return budgetItem.FindElements(ByTestId("budget-exceeded-badge")).Any(b => b.Displayed);
        }
    }
}
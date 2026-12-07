using OpenQA.Selenium;

namespace PersonalFinanceTests.UI.Pages
{
    public class TransactionsPage : BasePage
    {
        public TransactionsPage(IWebDriver driver, string baseUrl) : base(driver, baseUrl)
        {
        }

        public TransactionsPage Open()
        {
            Driver.Navigate().GoToUrl($"{BaseUrl}/Transactions");
            WaitForVisible(ByTestId("transaction-filter-form"));
            return this;
        }

        public void OpenCreateForm()
        {
            ExecuteAndWaitForReload(() => WaitForClickable(ByTestId("btn-create-transaction")).Click());
        }

        public void SubmitTransactionForm(
            string accountName,
            string categoryName,
            decimal amount,
            DateTime date,
            string description)
        {
            SelectOptionContainingText(ByTestId("select-transaction-account"), accountName);
            SelectOptionContainingText(ByTestId("select-transaction-category"), categoryName);
            FillDecimalInput(ByTestId("input-transaction-amount"), amount);
            FillDateInput(ByTestId("input-transaction-date"), date);
            FillInput(ByTestId("input-transaction-description"), description);

            ExecuteAndWaitForReload(() => WaitForClickable(ByTestId("btn-submit")).Click());
        }

        public void OpenEditFormByDescription(string description)
        {
            var row = FindTransactionRow(description);
            ExecuteAndWaitForReload(() => row.FindElement(ByTestId("btn-edit-transaction")).Click());
        }

        public void DeleteByDescription(string description)
        {
            var row = FindTransactionRow(description);
            ExecuteAndWaitForReload(() => row.FindElement(ByTestId("btn-delete-transaction")).Click());
        }

        public void ApplyFilter(string? searchTerm = null, string? typeText = null, string? accountName = null)
        {
            if (accountName is not null)
            {
                SelectOptionContainingText(ByTestId("filter-account"), accountName);
            }

            if (typeText is not null)
            {
                SelectOptionContainingText(ByTestId("filter-type"), typeText);
            }

            if (searchTerm is not null)
            {
                FillInput(ByTestId("filter-search"), searchTerm);
            }

            ExecuteAndWaitForReload(() => WaitForClickable(ByTestId("btn-apply-filter")).Click());
        }

        public void ResetFilter()
        {
            ExecuteAndWaitForReload(() => WaitForClickable(ByTestId("btn-reset-filter")).Click());
        }

        public bool HasTransactionWithDescription(string description)
        {
            return Driver.FindElements(TransactionRowLocator(description)).Any();
        }

        public int GetFilteredCount()
        {
            var text = WaitForVisible(ByTestId("filtered-count")).Text.Trim();
            return int.Parse(text);
        }

        public string GetFilteredIncomeText() => WaitForVisible(ByTestId("filtered-income")).Text.Trim();

        public string GetFilteredExpenseText() => WaitForVisible(ByTestId("filtered-expense")).Text.Trim();

        public bool IsEmptyStateVisible()
        {
            return Driver.FindElements(ByTestId("transactions-empty")).Any(e => e.Displayed);
        }

        private IWebElement FindTransactionRow(string description) => WaitForVisible(TransactionRowLocator(description));

        private static By TransactionRowLocator(string description) =>
            By.CssSelector($"tr[data-testid='transaction-row'][data-transaction-description='{description}']");
    }
}
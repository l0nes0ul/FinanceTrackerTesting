using OpenQA.Selenium;

namespace PersonalFinanceTests.UI.Pages
{
    public class AccountsPage : BasePage
    {
        public AccountsPage(IWebDriver driver, string baseUrl) : base(driver, baseUrl)
        {
        }

        public AccountsPage Open()
        {
            Driver.Navigate().GoToUrl($"{BaseUrl}/Accounts");
            WaitForVisible(ByTestId("accounts-table"));
            return this;
        }

        public void OpenCreateForm()
        {
            ExecuteAndWaitForReload(() => WaitForClickable(ByTestId("btn-create-account")).Click());
        }

        public void OpenTransferForm()
        {
            ExecuteAndWaitForReload(() => WaitForClickable(ByTestId("btn-transfer-funds")).Click());
        }

        public void SubmitCreateAccount(string name, string accountTypeText, decimal initialBalance)
        {
            FillInput(ByTestId("input-account-name"), name);
            SelectOptionContainingText(ByTestId("select-account-type"), accountTypeText);
            FillDecimalInput(ByTestId("input-account-balance"), initialBalance);
            ExecuteAndWaitForReload(() => WaitForClickable(ByTestId("btn-submit")).Click());
        }

        public void OpenEditForm(string accountName)
        {
            var row = FindAccountRow(accountName);
            ExecuteAndWaitForReload(() => row.FindElement(ByTestId("btn-edit-account")).Click());
        }

        public void SubmitEditAccount(string newName, string newTypeText)
        {
            FillInput(ByTestId("input-account-name"), newName);
            SelectOptionContainingText(ByTestId("select-account-type"), newTypeText);
            ExecuteAndWaitForReload(() => WaitForClickable(ByTestId("btn-submit")).Click());
        }

        public void ToggleArchive(string accountName)
        {
            var row = FindAccountRow(accountName);
            ExecuteAndWaitForReload(() => row.FindElement(ByTestId("btn-archive-account")).Click());
        }

        public void DeleteAccount(string accountName)
        {
            var row = FindAccountRow(accountName);
            ExecuteAndWaitForReload(() => row.FindElement(ByTestId("btn-delete-account")).Click());
        }

        public void SubmitTransfer(string sourceAccountName, string destinationAccountName, decimal amount)
        {
            SelectOptionContainingText(ByTestId("select-source-account"), sourceAccountName);
            SelectOptionContainingText(ByTestId("select-destination-account"), destinationAccountName);
            FillDecimalInput(ByTestId("input-transfer-amount"), amount);
            ExecuteAndWaitForReload(() => WaitForClickable(ByTestId("btn-submit-transfer")).Click());
        }

        public bool HasAccount(string accountName)
        {
            return Driver.FindElements(AccountRowLocator(accountName)).Any();
        }

        public string GetAccountBalance(string accountName)
        {
            return FindAccountRow(accountName).FindElement(ByTestId("account-balance")).Text.Trim();
        }

        public string GetAccountStatus(string accountName)
        {
            return FindAccountRow(accountName).FindElement(ByTestId("account-status")).Text.Trim();
        }

        public string GetAccountType(string accountName)
        {
            return FindAccountRow(accountName).FindElement(ByTestId("account-type")).Text.Trim();
        }

        private IWebElement FindAccountRow(string accountName) => WaitForVisible(AccountRowLocator(accountName));

        private static By AccountRowLocator(string accountName) =>
            By.CssSelector($"tr[data-testid='account-row'][data-account-name='{accountName}']");
    }
}
using OpenQA.Selenium;

namespace PersonalFinanceTests.UI.Pages
{
    public class CategoriesPage : BasePage
    {
        public CategoriesPage(IWebDriver driver, string baseUrl) : base(driver, baseUrl)
        {
        }

        public CategoriesPage Open()
        {
            Driver.Navigate().GoToUrl($"{BaseUrl}/Categories");
            WaitForVisible(ByTestId("categories-table"));
            return this;
        }

        public void FilterByIncome()
        {
            ExecuteAndWaitForReload(() => WaitForClickable(ByTestId("filter-category-income")).Click());
        }

        public void FilterByExpense()
        {
            ExecuteAndWaitForReload(() => WaitForClickable(ByTestId("filter-category-expense")).Click());
        }

        public void OpenCreateForm()
        {
            ExecuteAndWaitForReload(() => WaitForClickable(ByTestId("btn-create-category")).Click());
        }

        public void SubmitCategoryForm(string name, string typeText, decimal? monthlyLimit)
        {
            FillInput(ByTestId("input-category-name"), name);
            SelectOptionContainingText(ByTestId("select-category-type"), typeText);

            var limitInput = WaitForVisible(ByTestId("input-category-limit"));
            limitInput.Clear();
            if (monthlyLimit.HasValue)
            {
                FillDecimalInput(ByTestId("input-category-limit"), monthlyLimit.Value);
            }

            ExecuteAndWaitForReload(() => WaitForClickable(ByTestId("btn-submit")).Click());
        }

        public void OpenEditForm(string categoryName)
        {
            var row = FindCategoryRow(categoryName);
            ExecuteAndWaitForReload(() => row.FindElement(ByTestId("btn-edit-category")).Click());
        }

        public void DeleteCategory(string categoryName)
        {
            var row = FindCategoryRow(categoryName);
            ExecuteAndWaitForReload(() => row.FindElement(ByTestId("btn-delete-category")).Click());
        }

        public bool HasCategory(string categoryName)
        {
            return Driver.FindElements(CategoryRowLocator(categoryName)).Any();
        }

        public string GetCategoryLimit(string categoryName)
        {
            return FindCategoryRow(categoryName).FindElement(ByTestId("category-limit")).Text.Trim();
        }

        public IReadOnlyList<string> GetDisplayedCategoryTypes()
        {
            return Driver.FindElements(ByTestId("category-type"))
                .Select(e => e.Text.Trim())
                .ToList();
        }

        private IWebElement FindCategoryRow(string categoryName) => WaitForVisible(CategoryRowLocator(categoryName));

        private static By CategoryRowLocator(string categoryName) =>
            By.CssSelector($"tr[data-testid='category-row'][data-category-name='{categoryName}']");
    }
}
using System.Globalization;
using OpenQA.Selenium;
using OpenQA.Selenium.Support.UI;

namespace PersonalFinanceTests.UI.Pages
{
    public abstract class BasePage
    {
        protected readonly IWebDriver Driver;
        protected readonly WebDriverWait Wait;
        protected readonly string BaseUrl;

        protected BasePage(IWebDriver driver, string baseUrl)
        {
            Driver = driver;
            BaseUrl = baseUrl.TrimEnd('/');
            Wait = new WebDriverWait(driver, TimeSpan.FromSeconds(10));
        }

        public string GetPageTitle() => WaitForVisible(ByTestId("page-title")).Text.Trim();

        public string? GetSuccessAlert() => TryGetElementText(ByTestId("alert-success"));

        public string? GetWarningAlert() => TryGetElementText(ByTestId("alert-warning"));

        public string? GetErrorAlert() => TryGetElementText(ByTestId("alert-error"));

        public string GetValidationSummaryText()
        {
            var element = WaitForVisible(By.CssSelector("[data-testid='validation-summary'].validation-summary-errors"));
            return element.Text.Trim();
        }

        public void NavigateViaMenu(string navTestId)
        {
            ExecuteAndWaitForReload(() => WaitForClickable(ByTestId(navTestId)).Click());
        }

        protected static By ByTestId(string testId) => By.CssSelector($"[data-testid='{testId}']");

        protected IWebElement WaitForVisible(By locator)
        {
            return Wait.Until(driver =>
            {
                var elements = driver.FindElements(locator);
                return elements.FirstOrDefault(e => e.Displayed);
            })!;
        }

        protected IWebElement WaitForClickable(By locator)
        {
            return Wait.Until(driver =>
            {
                var element = driver.FindElements(locator).FirstOrDefault(e => e.Displayed && e.Enabled);
                return element;
            })!;
        }

        protected void ExecuteAndWaitForReload(Action triggerAction)
        {
            var previousDocument = Driver.FindElement(By.TagName("html"));
            triggerAction();

            Wait.Until(driver =>
            {
                try
                {
                    _ = previousDocument.Enabled;
                    return false;
                }
                catch (StaleElementReferenceException)
                {
                    return true;
                }
            });
        }

        protected void FillInput(By locator, string value)
        {
            var element = WaitForVisible(locator);
            element.Clear();
            element.SendKeys(value);
        }

        protected void FillDecimalInput(By locator, decimal value)
        {
            FillInput(locator, value.ToString("0.##", CultureInfo.InvariantCulture));
        }

        protected void FillDateInput(By locator, DateTime date)
        {
            var element = WaitForVisible(locator);
            var formatted = date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

            ((IJavaScriptExecutor)Driver).ExecuteScript(
                "arguments[0].value = arguments[1]; arguments[0].dispatchEvent(new Event('change', { bubbles: true }));",
                element,
                formatted);
        }

        protected void SelectOptionContainingText(By selectLocator, string partialText)
        {
            var selectElement = new SelectElement(WaitForVisible(selectLocator));
            var match = selectElement.Options.FirstOrDefault(o =>
                o.Text.Contains(partialText, StringComparison.OrdinalIgnoreCase))
                ?? throw new NoSuchElementException($"Option containing '{partialText}' was not found.");

            selectElement.SelectByText(match.Text);
        }

        protected string? TryGetElementText(By locator)
        {
            var element = Driver.FindElements(locator).FirstOrDefault(e => e.Displayed);
            return element?.Text.Trim();
        }
    }
}
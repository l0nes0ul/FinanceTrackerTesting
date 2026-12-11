using OpenQA.Selenium;

namespace PersonalFinanceTests.UI.Pages
{
    public class SavingsGoalsPage : BasePage
    {
        public SavingsGoalsPage(IWebDriver driver, string baseUrl) : base(driver, baseUrl)
        {
        }

        public SavingsGoalsPage Open()
        {
            Driver.Navigate().GoToUrl($"{BaseUrl}/SavingsGoals");
            WaitForVisible(ByTestId("page-title"));
            return this;
        }

        public void OpenCreateForm()
        {
            ExecuteAndWaitForReload(() => WaitForClickable(ByTestId("btn-create-goal")).Click());
        }

        public void SubmitGoalForm(string name, decimal targetAmount, decimal currentAmount, string accountPartialText)
        {
            FillInput(ByTestId("input-goal-name"), name);
            FillDecimalInput(ByTestId("input-goal-target"), targetAmount);
            FillDecimalInput(ByTestId("input-goal-current"), currentAmount);
            SelectOptionContainingText(ByTestId("select-goal-account"), accountPartialText);

            ExecuteAndWaitForReload(() => WaitForClickable(ByTestId("btn-submit")).Click());
        }

        public void ContributeToGoal(string goalName, decimal amount)
        {
            var card = FindGoalCard(goalName);
            var input = card.FindElement(ByTestId("input-contribute-amount"));
            input.Clear();
            input.SendKeys(amount.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture));

            ExecuteAndWaitForReload(() => card.FindElement(ByTestId("btn-contribute")).Click());
        }

        public void DeleteGoal(string goalName)
        {
            var card = FindGoalCard(goalName);
            ExecuteAndWaitForReload(() => card.FindElement(ByTestId("btn-delete-goal")).Click());
        }

        public bool HasGoal(string goalName)
        {
            return Driver.FindElements(GoalCardLocator(goalName)).Any();
        }

        public string GetGoalCurrentAmount(string goalName)
        {
            return FindGoalCard(goalName).FindElement(ByTestId("goal-current")).Text.Trim();
        }

        public string GetGoalStatus(string goalName)
        {
            return FindGoalCard(goalName).FindElement(ByTestId("goal-status")).Text.Trim();
        }

        private IWebElement FindGoalCard(string goalName) => WaitForVisible(GoalCardLocator(goalName));

        private static By GoalCardLocator(string goalName) =>
            By.CssSelector($"div[data-testid='goal-card'][data-goal-name='{goalName}']");
    }
}
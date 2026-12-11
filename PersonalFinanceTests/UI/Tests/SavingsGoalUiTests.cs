using PersonalFinanceTests.UI.Infrastructure;
using PersonalFinanceTests.UI.Pages;

namespace PersonalFinanceTests.UI.Tests
{
    [Collection("UiTests")]
    public class SavingsGoalUiTests : UiTestBase
    {
        public SavingsGoalUiTests(AppServerFixture server) : base(server)
        {
        }

        /// <summary>
        /// Перевіряє сценарій створення цілі заощаджень, її поповнення до 100% та видалення.
        /// </summary>
        [Fact]
        public void SavingsGoalLifecycle_CreateContributeToCompleteAndDelete_CompletesSuccessfully()
        {
            // Arrange
            var goalsPage = new SavingsGoalsPage(Driver, BaseUrl);
            var goalName = $"Laptop {UniqueSuffix()}";

            // Act 1
            goalsPage.Open();
            goalsPage.OpenCreateForm();
            goalsPage.SubmitGoalForm(goalName, 500m, 200m, "Main Card");

            // Assert 1
            Assert.Contains("created successfully", goalsPage.GetSuccessAlert());
            Assert.True(goalsPage.HasGoal(goalName));
            Assert.Equal("$200.00", goalsPage.GetGoalCurrentAmount(goalName));
            Assert.Equal("40%", goalsPage.GetGoalStatus(goalName));

            // Act 2
            goalsPage.ContributeToGoal(goalName, 300m);

            // Assert 2
            Assert.Equal("$500.00", goalsPage.GetGoalCurrentAmount(goalName));
            Assert.Equal("Completed", goalsPage.GetGoalStatus(goalName));

            // Act 3
            goalsPage.DeleteGoal(goalName);

            // Assert 3
            Assert.Contains("deleted successfully", goalsPage.GetSuccessAlert());
            Assert.False(goalsPage.HasGoal(goalName));
        }

        /// <summary>
        /// Перевіряє відображення помилки при спробі поповнити ціль на суму більшу за залишок до targetAmount.
        /// </summary>
        [Fact]
        public void ContributeToGoal_AmountExceedingRemainingTarget_DisplaysErrorAlert()
        {
            // Arrange
            var goalsPage = new SavingsGoalsPage(Driver, BaseUrl);
            var goalName = $"Phone {UniqueSuffix()}";

            goalsPage.Open();
            goalsPage.OpenCreateForm();
            goalsPage.SubmitGoalForm(goalName, 400m, 300m, "Main Card");

            // Act
            goalsPage.ContributeToGoal(goalName, 150m);

            // Assert
            Assert.Contains("cannot exceed the remaining target amount", goalsPage.GetErrorAlert());
            Assert.Equal("$300.00", goalsPage.GetGoalCurrentAmount(goalName));
        }

        /// <summary>
        /// Перевіряє валідацію при створенні цілі заощаджень з від'ємною цільовою сумою.
        /// </summary>
        [Fact]
        public void CreateGoal_NegativeTargetAmount_DisplaysValidationError()
        {
            // Arrange
            var goalsPage = new SavingsGoalsPage(Driver, BaseUrl);
            goalsPage.Open();
            goalsPage.OpenCreateForm();

            // Act
            goalsPage.SubmitGoalForm($"Invalid {UniqueSuffix()}", -100m, 0m, "Main Card");

            // Assert
            Assert.Contains("Target amount must be greater than zero", goalsPage.GetValidationSummaryText());
        }
    }
}
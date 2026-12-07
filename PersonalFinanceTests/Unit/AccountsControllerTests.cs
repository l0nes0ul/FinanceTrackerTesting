using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Moq;
using PersonalFinance.Web.Controllers;
using PersonalFinance.Web.Models;
using PersonalFinance.Web.Models.Enums;
using PersonalFinance.Web.Services.Exceptions;
using PersonalFinance.Web.Services.Interfaces;
using PersonalFinance.Web.ViewModels;

namespace PersonalFinanceTests.Unit
{
    public class AccountsControllerTests
    {
        private static (AccountsController Controller, Mock<IAccountService> ServiceMock) CreateSut()
        {
            var serviceMock = new Mock<IAccountService>();
            var controller = new AccountsController(serviceMock.Object)
            {
                TempData = new TempDataDictionary(new DefaultHttpContext(), Mock.Of<ITempDataProvider>())
            };

            return (controller, serviceMock);
        }

        /// <summary>
        /// Перевіряє, що Index повертає ViewResult зі списком рахунків.
        /// </summary>
        [Fact]
        public async Task Index_AccountsExist_ReturnsViewResult()
        {
            // Arrange
            var (controller, serviceMock) = CreateSut();
            serviceMock
                .Setup(s => s.GetAllAsync(true))
                .ReturnsAsync(new List<Account> {new() {Id = 1, Name = "Main Card"}});

            // Act
            var result = await controller.Index();

            // Assert
            Assert.IsType<ViewResult>(result);
        }

        /// <summary>
        /// Перевіряє переадресацію на Index після успішного створення рахунку.
        /// </summary>
        [Fact]
        public async Task Create_ValidModel_RedirectsToIndexAction()
        {
            // Arrange
            var (controller, serviceMock) = CreateSut();
            var model = new AccountFormViewModel {Name = "Travel Card", Type = AccountType.Card, Balance = 300m};
            serviceMock
                .Setup(s => s.CreateAsync(It.IsAny<Account>()))
                .ReturnsAsync(new Account {Id = 1, Name = "Travel Card"});

            // Act
            var result = await controller.Create(model);

            // Assert
            Assert.Equal("Index", (result as RedirectToActionResult)?.ActionName);
        }

        /// <summary>
        /// Перевіряє повернення форми створення при невалідному ModelState.
        /// </summary>
        [Fact]
        public async Task Create_InvalidModelState_ReturnsViewResult()
        {
            // Arrange
            var (controller, _) = CreateSut();
            var model = new AccountFormViewModel {Name = ""};
            controller.ModelState.AddModelError("Name", "Account name is required.");

            // Act
            var result = await controller.Create(model);

            // Assert
            Assert.IsType<ViewResult>(result);
        }

        /// <summary>
        /// Перевіряє додавання помилки в ModelState при порушенні бізнес-правила під час створення.
        /// </summary>
        [Fact]
        public async Task Create_BusinessRuleException_MakesModelStateInvalid()
        {
            // Arrange
            var (controller, serviceMock) = CreateSut();
            var model = new AccountFormViewModel {Name = "Main Card", Balance = 100m};
            serviceMock
                .Setup(s => s.CreateAsync(It.IsAny<Account>()))
                .ThrowsAsync(new BusinessRuleException("Duplicate account name."));

            // Act
            await controller.Create(model);

            // Assert
            Assert.False(controller.ModelState.IsValid);
        }

        /// <summary>
        /// Перевіряє повернення 404 NotFound для неіснуючого рахунку на сторінці редагування.
        /// </summary>
        [Fact]
        public async Task Edit_NonExistentAccountId_ReturnsNotFoundResult()
        {
            // Arrange
            var (controller, serviceMock) = CreateSut();
            serviceMock.Setup(s => s.GetByIdAsync(404)).ReturnsAsync((Account?)null);

            // Act
            var result = await controller.Edit(404);

            // Assert
            Assert.IsType<NotFoundResult>(result);
        }

        /// <summary>
        /// Перевіряє запис повідомлення про помилку в TempData при забороненому видаленні рахунку.
        /// </summary>
        [Fact]
        public async Task Delete_AccountWithTransactions_SetsErrorMessageInTempData()
        {
            // Arrange
            var (controller, serviceMock) = CreateSut();
            serviceMock
                .Setup(s => s.DeleteAsync(1))
                .ThrowsAsync(new BusinessRuleException("Cannot delete account with transactions."));

            // Act
            await controller.Delete(1);

            // Assert
            Assert.Equal("Cannot delete account with transactions.", controller.TempData["ErrorMessage"]);
        }

        /// <summary>
        /// Перевіряє переадресацію на Index після успішного переказу між рахунками.
        /// </summary>
        [Fact]
        public async Task Transfer_ValidTransferModel_RedirectsToIndexAction()
        {
            // Arrange
            var (controller, serviceMock) = CreateSut();
            var model = new TransferViewModel {SourceAccountId = 1, DestinationAccountId = 2, Amount = 150m};
            serviceMock.Setup(s => s.TransferAsync(1, 2, 150m)).Returns(Task.CompletedTask);

            // Act
            var result = await controller.Transfer(model);

            // Assert
            Assert.Equal("Index", (result as RedirectToActionResult)?.ActionName);
        }

        /// <summary>
        /// Перевіряє повернення ViewResult при помилці бізнес-логіки під час переказу.
        /// </summary>
        [Fact]
        public async Task Transfer_InsufficientFunds_ReturnsViewResult()
        {
            // Arrange
            var (controller, serviceMock) = CreateSut();
            var model = new TransferViewModel {SourceAccountId = 1, DestinationAccountId = 2, Amount = 50000m};
            serviceMock
                .Setup(s => s.TransferAsync(1, 2, 50000m))
                .ThrowsAsync(new BusinessRuleException("Insufficient funds."));

            // Act
            var result = await controller.Transfer(model);

            // Assert
            Assert.IsType<ViewResult>(result);
        }
    }
}
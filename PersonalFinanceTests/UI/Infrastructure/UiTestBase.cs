using OpenQA.Selenium;
using OpenQA.Selenium.Chrome;

namespace PersonalFinanceTests.UI.Infrastructure
{
    public abstract class UiTestBase : IDisposable
    {
        protected IWebDriver Driver {get;}
        protected string BaseUrl {get;}

        protected UiTestBase(AppServerFixture server)
        {
            BaseUrl = server.BaseUrl;

            var options = new ChromeOptions();
            options.AddArgument("--window-size=1440,900");
            options.AddArgument("--no-sandbox");
            options.AddArgument("--disable-dev-shm-usage");

            var runHeadless = !string.Equals(
                Environment.GetEnvironmentVariable("UI_HEADLESS"),
                "false",
                StringComparison.OrdinalIgnoreCase);

            if (runHeadless)
            {
                options.AddArgument("--headless=new");
            }

            Driver = new ChromeDriver(options);
        }

        protected static string UniqueSuffix() => Guid.NewGuid().ToString("N")[..6];

        public void Dispose()
        {
            Driver.Quit();
            Driver.Dispose();
            GC.SuppressFinalize(this);
        }
    }
}
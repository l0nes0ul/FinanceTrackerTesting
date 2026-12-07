using System.Diagnostics;

namespace PersonalFinanceTests.UI.Infrastructure
{
    public class AppServerFixture : IAsyncLifetime
    {
        private Process? _serverProcess;
        private string? _tempDbPath;

        public string BaseUrl {get;} = "http://127.0.0.1:5199";

        public async Task InitializeAsync()
        {
            var webProjectDir = LocateWebProjectDirectory();
            _tempDbPath = Path.Combine(Path.GetTempPath(), $"pf_uitests_{Guid.NewGuid():N}.db");

            var startInfo = new ProcessStartInfo
            {
                FileName = "dotnet",
                Arguments = $"run --no-build --no-launch-profile --urls {BaseUrl}",
                WorkingDirectory = webProjectDir,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };

            startInfo.Environment["ASPNETCORE_ENVIRONMENT"] = "Development";
            startInfo.Environment["ConnectionStrings__DefaultConnection"] = $"Data Source={_tempDbPath}";

            _serverProcess = Process.Start(startInfo)
                ?? throw new InvalidOperationException("Failed to start the PersonalFinance.Web server process.");

            _serverProcess.BeginOutputReadLine();
            _serverProcess.BeginErrorReadLine();

            await WaitForServerReadyAsync();
        }

        public Task DisposeAsync()
        {
            if (_serverProcess is {HasExited: false})
            {
                _serverProcess.Kill(entireProcessTree: true);
                _serverProcess.WaitForExit(5000);
            }

            _serverProcess?.Dispose();

            TryDeleteFile(_tempDbPath);
            TryDeleteFile(_tempDbPath is not null ? $"{_tempDbPath}-wal" : null);
            TryDeleteFile(_tempDbPath is not null ? $"{_tempDbPath}-shm" : null);

            return Task.CompletedTask;
        }

        private async Task WaitForServerReadyAsync()
        {
            using var httpClient = new HttpClient {Timeout = TimeSpan.FromSeconds(2)};
            var deadline = DateTime.UtcNow.AddSeconds(30);

            while (DateTime.UtcNow < deadline)
            {
                if (_serverProcess is {HasExited: true})
                {
                    throw new InvalidOperationException(
                        $"Web server process exited unexpectedly with code {_serverProcess.ExitCode}.");
                }

                try
                {
                    using var response = await httpClient.GetAsync(BaseUrl);
                    if (response.IsSuccessStatusCode)
                    {
                        return;
                    }
                }
                catch
                {
                    // Сервер ще піднімається, тому повторюємо спробу після короткої паузи
                }

                await Task.Delay(300);
            }

            throw new TimeoutException($"Web server at {BaseUrl} did not become ready within 30 seconds.");
        }

        private static string LocateWebProjectDirectory()
        {
            var current = new DirectoryInfo(AppContext.BaseDirectory);

            while (current is not null)
            {
                var candidate = Path.Combine(current.FullName, "PersonalFinance.Web");
                if (File.Exists(Path.Combine(candidate, "PersonalFinance.Web.csproj")))
                {
                    return candidate;
                }

                current = current.Parent;
            }

            throw new DirectoryNotFoundException("Could not locate the PersonalFinance.Web project directory.");
        }

        private static void TryDeleteFile(string? path)
        {
            if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
            {
                return;
            }

            try
            {
                File.Delete(path);
            }
            catch
            {
                
            }
        }
    }
}
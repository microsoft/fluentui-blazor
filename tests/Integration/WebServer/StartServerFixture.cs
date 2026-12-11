// ------------------------------------------------------------------------
// This file is licensed to you under the MIT License.
// ------------------------------------------------------------------------

using System.Collections.Concurrent;
using Microsoft.AspNetCore.Builder;
using Microsoft.Playwright;
using Xunit;
using Xunit.v3;

namespace Microsoft.FluentUI.AspNetCore.Components.IntegrationTests.WebServer;

/// <summary>
/// Shares the web server and headless browsers for the lifetime of the test assembly.
/// </summary>
public class StartServerFixture : IAsyncLifetime, INotifyTestLifecycle
{
    private const string PROJECT_FILENAME = "Components.IntegrationTests.csproj";
    private readonly ConcurrentDictionary<string, Lazy<Task<IBrowser>>> _browsers = new(StringComparer.Ordinal);
    private readonly ConcurrentDictionary<string, (int ServerLogStartIndex, ConcurrentQueue<string> BrowserLogs)> _testLogs = new(StringComparer.Ordinal);
    private readonly TestLogProvider _serverLogs = new();
    private WebApplication? _application;
    private IPlaywright? _playwright;

    /// <summary>
    /// Gets the server URL.
    /// </summary>
    public string BaseUrl => _application?.Urls.Single()
        ?? throw new InvalidOperationException("The test server has not been initialized.");

    /// <summary>
    /// Gets the folder where the screenshots are saved.
    /// </summary>
    public string ScreenshotsFolder => Path.Combine(AppContext.BaseDirectory, "Screenshots") + Path.DirectorySeparatorChar;

    /// <summary>
    /// Starts the server on an available port and initializes Playwright.
    /// </summary>
    public async ValueTask InitializeAsync()
    {
        _application = Program.CreateApplication(GetProjectFolder(), _serverLogs);
        _application.Urls.Add("http://127.0.0.1:0");
        await _application.StartAsync();
        _playwright = await Playwright.Playwright.CreateAsync();
    }

    /// <summary>
    /// Buffers browser diagnostics for the current test.
    /// </summary>
    public Action<string> GetBrowserLogWriter()
    {
        var test = TestContext.Current.Test
            ?? throw new InvalidOperationException("Browser diagnostics require an active test.");
        return _testLogs[test.UniqueID].BrowserLogs.Enqueue;
    }

    /// <inheritdoc />
    public void OnTestStarting(IXunitTest test)
    {
        _testLogs[test.UniqueID] = (_serverLogs.MessageCount, []);
    }

    /// <inheritdoc />
    public void OnTestFinished(IXunitTest test)
    {
        if (!_testLogs.TryRemove(test.UniqueID, out var logs))
        {
            throw new InvalidOperationException("Test diagnostics have not been initialized.");
        }

        if (TestContext.Current.TestState?.Result != TestResult.Failed)
        {
            return;
        }

        var output = TestContext.Current.TestOutputHelper
            ?? throw new InvalidOperationException("Failed test diagnostics require an output helper.");

        output.WriteLine("Server logs:");
        _serverLogs.WriteTo(output, logs.ServerLogStartIndex);
        output.WriteLine("Browser logs:");
        foreach (var message in logs.BrowserLogs)
        {
            output.WriteLine(message);
        }
    }

    /// <summary>
    /// Lazily launches one headless browser per engine, including concurrent requests.
    /// </summary>
    public Task<IBrowser> GetBrowserAsync(string browserName = "chromium")
    {
        var playwright = _playwright
            ?? throw new InvalidOperationException("Playwright has not been initialized.");
        var browserType = browserName switch
        {
            "chromium" => playwright.Chromium,
            "firefox" => playwright.Firefox,
            "webkit" => playwright.Webkit,
            _ => throw new ArgumentOutOfRangeException(nameof(browserName), browserName, "Unsupported browser engine.")
        };

        return _browsers.GetOrAdd(browserName, _ => new Lazy<Task<IBrowser>>(
            () => browserType.LaunchAsync(new BrowserTypeLaunchOptions { Headless = true }))).Value;
    }

    /// <summary>
    /// Closes the shared browsers and stops the server after all tests finish.
    /// </summary>
    public async ValueTask DisposeAsync()
    {
        try
        {
            await Task.WhenAll(_browsers.Values.Where(browser => browser.IsValueCreated).Select(async browser =>
            {
                await (await browser.Value).CloseAsync();
            }));
        }
        finally
        {
            _playwright?.Dispose();
            if (_application is not null)
            {
                try
                {
                    await _application.StopAsync();
                }
                finally
                {
                    await _application.DisposeAsync();
                }
            }
        }
    }

    private string GetProjectFolder()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !directory.GetFiles(PROJECT_FILENAME).Any())
        {
            directory = directory.Parent;
        }

        return directory?.FullName ?? throw new FileNotFoundException($"Project '{PROJECT_FILENAME}' file not found.");
    }
}

// ------------------------------------------------------------------------
// This file is licensed to you under the MIT License.
// ------------------------------------------------------------------------

using Microsoft.FluentUI.AspNetCore.Components.IntegrationTests.WebServer;
using Microsoft.Playwright;
using Xunit;

namespace Microsoft.FluentUI.AspNetCore.Components.IntegrationTests.Components;

#pragma warning disable CS0612 // Type or member is obsolete

public abstract class FluentPlaywrightBaseTest : IAsyncDisposable
{
    private readonly List<IBrowserContext> _contexts = [];
    private readonly List<JavaScriptCoverageCollector> _coverageCollectors = [];

    /// <summary>
    /// Constructor for the FluentPlaywrightBaseTest
    /// </summary>
    /// <param name="output"></param>
    /// <param name="server"></param>
    protected FluentPlaywrightBaseTest(ITestOutputHelper output, StartServerFixture server)
    {
        Trace = output;
        Server = server;
    }

    /// <summary>
    /// Output helper for logging
    /// </summary>
    public virtual ITestOutputHelper Trace { get; set; }

    /// <summary>
    /// Server fixture for starting the server
    /// </summary>
    protected virtual StartServerFixture Server { get; set; }

    public async Task<IPage> WaitOpenPageAsync(
        string url,
        string browserName = "chromium",
        BrowserNewContextOptions? contextOptions = null)
    {
        var browser = await Server.GetBrowserAsync(browserName);
        var context = await browser.NewContextAsync(contextOptions);
        _contexts.Add(context);

        var page = await context.NewPageAsync();
        var log = Server.GetBrowserLogWriter();
        page.Console += (_, message) => log($"Browser [{message.Type}]: {message.Text}");
        page.PageError += (_, error) => log($"Browser [pageerror]: {error}");

        var coverageDirectory = Environment.GetEnvironmentVariable("FLUENTUI_TS_COVERAGE_DIRECTORY");
        if (browserName == "chromium" && !string.IsNullOrWhiteSpace(coverageDirectory))
        {
            _coverageCollectors.Add(await JavaScriptCoverageCollector.StartAsync(page, coverageDirectory));
        }

        await page.GotoAsync($"{Server.BaseUrl}{url}");
        await Assertions.Expect(page.GetByTestId("interactive-ready")).ToHaveCountAsync(1);

        return page;
    }

    public async ValueTask DisposeAsync()
    {
        try
        {
            await Task.WhenAll(_coverageCollectors.Select(collector => collector.SaveAsync()));
        }
        finally
        {
            _coverageCollectors.Clear();
            await Task.WhenAll(_contexts.Select(context => context.CloseAsync()));
            _contexts.Clear();
        }
    }
}

#pragma warning restore CS0612 // Type or member is obsolete

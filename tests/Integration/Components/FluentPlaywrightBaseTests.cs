// ------------------------------------------------------------------------
// This file is licensed to you under the MIT License.
// ------------------------------------------------------------------------

using Microsoft.FluentUI.AspNetCore.Components.IntegrationTests.WebServer;
using Microsoft.Playwright;
using Xunit;

namespace Microsoft.FluentUI.AspNetCore.Components.IntegrationTests.Components;

public class FluentPlaywrightBaseTests(ITestOutputHelper output, StartServerFixture server)
{
    [Fact]
    public async Task WaitOpenPageAsync_SeparateTests_ReuseBrowserAndIsolateStorage()
    {
        await using var firstTest = new BrowserTest(output, server);
        await using var secondTest = new BrowserTest(output, server);
        var browsers = await Task.WhenAll(server.GetBrowserAsync(), server.GetBrowserAsync());
        var firstPage = await firstTest.WaitOpenPageAsync("/button/default");
        await firstPage.Context.AddCookiesAsync(
            [new Cookie { Name = "isolation", Value = "first-test", Url = server.BaseUrl }]);
        await firstPage.EvaluateAsync("() => localStorage.setItem('isolation', 'first-test')");

        var secondPage = await secondTest.WaitOpenPageAsync("/button/default");

        Assert.Same(browsers[0], browsers[1]);
        Assert.Same(firstPage.Context.Browser, secondPage.Context.Browser);
        Assert.NotSame(firstPage.Context, secondPage.Context);
        Assert.Equal("first-test", await firstPage.EvaluateAsync<string>("() => localStorage.getItem('isolation')"));
        Assert.Null(await secondPage.EvaluateAsync<string?>("() => localStorage.getItem('isolation')"));
        Assert.DoesNotContain(await secondPage.Context.CookiesAsync(), cookie => cookie.Name == "isolation");
    }

    [Fact]
    public async Task DisposeAsync_CompletedTest_ClosesContextAndKeepsSharedBrowser()
    {
        await using var completedTest = new BrowserTest(output, server);
        var page = await completedTest.WaitOpenPageAsync("/button/default");
        var browser = await server.GetBrowserAsync();

        await completedTest.DisposeAsync();

        Assert.True(page.IsClosed);
        Assert.DoesNotContain(page.Context, browser.Contexts);
        Assert.True(browser.IsConnected);
        await using var nextTest = new BrowserTest(output, server);
        var nextPage = await nextTest.WaitOpenPageAsync("/button/default");
        Assert.Same(browser, nextPage.Context.Browser);
    }

    [Fact]
    public async Task WaitOpenPageAsync_BrowserDiagnostics_DoesNotWriteSuccessfulTestOutput()
    {
        await using var test = new BrowserTest(output, server);
        var page = await test.WaitOpenPageAsync("/button/default");

        await page.EvaluateAsync("() => { console.log('buffered message'); console.error('buffered error'); }");

        Assert.Empty(output.Output);
    }

    private sealed class BrowserTest(ITestOutputHelper output, StartServerFixture server)
        : FluentPlaywrightBaseTest(output, server);
}

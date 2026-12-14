// ------------------------------------------------------------------------
// This file is licensed to you under the MIT License.
// ------------------------------------------------------------------------

using Microsoft.FluentUI.AspNetCore.Components.IntegrationTests.Components;
using Microsoft.FluentUI.AspNetCore.Components.IntegrationTests.WebServer;
using Microsoft.Playwright;
using Xunit;

namespace Microsoft.FluentUI.AspNetCore.Components.IntegrationTests.Charts;

public class FluentDonutChartTests : FluentPlaywrightBaseTest
{
    public FluentDonutChartTests(ITestOutputHelper output, StartServerFixture server)
        : base(output, server)
    {
    }

    [Fact]
    public async Task FluentDonutChart_Default_RendersSegmentsAsync()
    {
        var page = await WaitOpenPageAsync("/charts/donut/default");
        var chart = page.Locator("#donut-chart");

        await Assertions.Expect(chart.Locator("svg path.arc")).ToHaveCountAsync(2);
        await Assertions.Expect(chart.GetByRole(AriaRole.Img, new() { Name = "First, 30.", Exact = true }))
                        .ToBeVisibleAsync();
        await Assertions.Expect(chart.GetByRole(AriaRole.Img, new() { Name = "Second, 70.", Exact = true }))
                        .ToBeVisibleAsync();
    }

    [Fact]
    public async Task FluentDonutChart_UpdateValue_UpdatesCenterTextAsync()
    {
        var page = await WaitOpenPageAsync("/charts/donut/default");
        var centerText = page.Locator("#donut-chart svg text.text-inside-donut");
        await Assertions.Expect(centerText).ToHaveTextAsync("100");

        await page.GetByRole(AriaRole.Button, new() { Name = "Show total", Exact = true }).ClickAsync();

        await Assertions.Expect(centerText).ToHaveTextAsync("Total: 100");
    }
}

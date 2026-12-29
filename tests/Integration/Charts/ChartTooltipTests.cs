// ------------------------------------------------------------------------
// This file is licensed to you under the MIT License.
// ------------------------------------------------------------------------

using Microsoft.FluentUI.AspNetCore.Components.IntegrationTests.Components;
using Microsoft.FluentUI.AspNetCore.Components.IntegrationTests.WebServer;
using Microsoft.Playwright;
using Xunit;

namespace Microsoft.FluentUI.AspNetCore.Components.IntegrationTests.Charts;

public class ChartTooltipTests : FluentPlaywrightBaseTest
{
    public ChartTooltipTests(ITestOutputHelper output, StartServerFixture server)
        : base(output, server)
    {
    }

    [Fact]
    public async Task FluentScatterChart_Hover_RendersLegendAndCategoriesAsTextAsync()
    {
        var page = await WaitOpenPageAsync("/charts/tooltip");
        var chart = page.Locator("#scatter-chart");
        var tooltip = chart.Locator(".tooltip-body");

        await chart.Locator(".scatter-point").HoverAsync();

        await Assertions.Expect(tooltip.Locator(".tooltip-header")).ToHaveTextAsync("<i>East</i>");
        await Assertions.Expect(tooltip.Locator(".tooltip-legend-text")).ToHaveTextAsync("<b>Sales &amp; support</b>");
        await Assertions.Expect(tooltip.Locator(".tooltip-primary-value")).ToHaveTextAsync("<u>High</u>");
        await Assertions.Expect(tooltip.Locator("[data-test]")).ToHaveCountAsync(0);
    }

    [Fact]
    public async Task FluentLineChart_RendererUsingDefaultHtml_RendersCalloutAsTextAsync()
    {
        var page = await WaitOpenPageAsync("/charts/tooltip");
        var chart = page.Locator("#line-chart");

        await chart.Locator(".data-point-focus-target").First.FocusAsync();
        await chart.EvaluateAsync("chart => chart.setTooltipRenderer((point, renderDefault) => renderDefault(point))");

        await Assertions.Expect(chart.Locator(".tooltip-custom-content .tooltip-primary-value")).ToHaveTextAsync("<b>Ten</b>");
    }
}

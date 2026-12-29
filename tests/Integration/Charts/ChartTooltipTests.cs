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

        // Keep the FAST template from satisfying the assertions before the HTML renderer runs.
        await chart.EvaluateAsync("chart => chart.setTooltipRenderer(() => '')");
        await chart.Locator(".scatter-point").First.HoverAsync();
        await tooltip.WaitForAsync(new() { State = WaitForSelectorState.Attached });
        await chart.EvaluateAsync("chart => chart.setTooltipRenderer((point, renderDefault) => renderDefault(point))");

        await Assertions.Expect(tooltip.Locator(".tooltip-header")).ToHaveTextAsync("<i>East</i>");
        await Assertions.Expect(tooltip.Locator(".tooltip-legend-text")).ToHaveTextAsync("<b>Sales &amp; support</b>");
        await Assertions.Expect(tooltip.Locator(".tooltip-primary-value")).ToHaveTextAsync("<u>High</u>");
        await Assertions.Expect(tooltip.Locator("[data-test]")).ToHaveCountAsync(0);
    }

    [Fact]
    public async Task FluentScatterChart_NonFiniteXAndInvalidColor_RendersLabelWithFallbackColorAsync()
    {
        var page = await WaitOpenPageAsync("/charts/tooltip");
        var chart = page.Locator("#scatter-chart");
        var point = chart.Locator(".scatter-point").Last;
        var tooltip = chart.Locator(".tooltip-body");

        await FocusChartPointAsync(point);

        await Assertions.Expect(tooltip.Locator(".tooltip-header")).ToHaveTextAsync("null");
        await Assertions.Expect(tooltip.Locator(".tooltip-primary-value")).ToHaveTextAsync("Low");
        Assert.True(await point.EvaluateAsync<bool>("point => CSS.supports('color', point.getAttribute('stroke'))"));
        await Assertions.Expect(tooltip.Locator(".tooltip-info")).ToHaveCSSAsync("opacity", "1");
    }

    [Fact]
    public async Task FluentLineChart_RendererUsingDefaultHtml_RendersCalloutAsTextAsync()
    {
        var page = await WaitOpenPageAsync("/charts/tooltip");
        var chart = page.Locator("#line-chart");

        await FocusChartPointAsync(chart.Locator(".data-point-focus-target").First);
        await chart.Locator(".tooltip-custom-content").WaitForAsync(new() { State = WaitForSelectorState.Attached });
        await chart.EvaluateAsync("chart => chart.setTooltipRenderer((point, renderDefault) => renderDefault(point))");

        await Assertions.Expect(chart.Locator(".tooltip-custom-content .tooltip-primary-value")).ToHaveTextAsync("<b>Ten</b>");
    }

    private static async Task FocusChartPointAsync(ILocator point)
    {
        // A trial hover retries if the initial layout replaces the SVG point, without opening the tooltip.
        await point.HoverAsync(new() { Trial = true });
        await point.FocusAsync();
    }
}

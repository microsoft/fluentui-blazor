// ------------------------------------------------------------------------
// This file is licensed to you under the MIT License.
// ------------------------------------------------------------------------

using Microsoft.FluentUI.AspNetCore.Components.IntegrationTests.WebServer;
using Microsoft.Playwright;
using Xunit;

namespace Microsoft.FluentUI.AspNetCore.Components.IntegrationTests.Components.Popover;

public class FluentPopoverTests : FluentPlaywrightBaseTest
{
    public FluentPopoverTests(ITestOutputHelper output, StartServerFixture server)
        : base(output, server)
    {
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public async Task FluentPopover_ContentResizes_RemainsAnchored(bool rtl, bool above)
    {
        var page = await WaitOpenPageAsync("/popover/resize");
        await page.SetViewportSizeAsync(800, 600);
        await page.Locator("#anchor").EvaluateAsync("(element, rtl) => element.dir = rtl ? 'rtl' : 'ltr'", rtl);
        await page.Locator("#anchor").EvaluateAsync("(element, above) => element.style.top = above ? '570px' : '50px'", above);
        var popover = page.Locator("#resizing-popover");
        await popover.EvaluateAsync("element => element.opened = true");
        await ExpectAnchoredAsync(page, above);

        await page.Locator("#popover-content").EvaluateAsync("element => { element.style.height = '50px'; element.style.width = '250px'; }");
        await ExpectAnchoredAsync(page, above);

        await page.Locator("#popover-content").EvaluateAsync("element => { element.style.height = '250px'; element.style.width = '100px'; }");
        await ExpectAnchoredAsync(page, above);

        await popover.EvaluateAsync("element => element.opened = false");
        await popover.EvaluateAsync("element => element.opened = true");
        await ExpectAnchoredAsync(page, above);
        await page.Locator("#popover-content").EvaluateAsync("element => element.style.height = '75px'");
        await ExpectAnchoredAsync(page, above);

        await popover.EvaluateAsync("element => element.shadowRoot.querySelector('[part=dialog]').hidePopover()");
        await Assertions.Expect(popover).ToHaveAttributeAsync("opened", "false");
        await popover.EvaluateAsync("element => element.opened = true");
        await ExpectAnchoredAsync(page, above);
        await page.Locator("#popover-content").EvaluateAsync("element => element.style.height = '125px'");
        await ExpectAnchoredAsync(page, above);
    }

    private static async Task ExpectAnchoredAsync(IPage page, bool above)
    {
        await page.WaitForFunctionAsync("""
            above => {
                const anchor = document.querySelector('#anchor');
                const popover = document.querySelector('#resizing-popover');
                const dialog = popover.shadowRoot.querySelector('[part="dialog"]');
                const anchorRect = anchor.getBoundingClientRect();
                const dialogRect = dialog.getBoundingClientRect();
                const rtl = getComputedStyle(anchor).direction === 'rtl';
                // Initial anchor polling must finish so it cannot mask a missing content-resize update.
                const observed = popover.lastAnchorRect;
                return observed && observed.left === anchorRect.left && observed.top === anchorRect.top &&
                    observed.width === anchorRect.width && observed.height === anchorRect.height &&
                    Math.abs(above ? dialogRect.bottom - anchorRect.top : dialogRect.top - anchorRect.bottom) < 1 &&
                    Math.abs((rtl ? dialogRect.right - anchorRect.right : dialogRect.left - anchorRect.left)) < 1;
            }
            """, above, options: new PageWaitForFunctionOptions { Timeout = 5000 });
    }
}

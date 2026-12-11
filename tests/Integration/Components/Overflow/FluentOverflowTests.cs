// ------------------------------------------------------------------------
// This file is licensed to you under the MIT License.
// ------------------------------------------------------------------------

using System.Globalization;
using System.Text.RegularExpressions;
using Microsoft.FluentUI.AspNetCore.Components.IntegrationTests.WebServer;
using Microsoft.Playwright;
using Xunit;
using Xunit.Abstractions;

namespace Microsoft.FluentUI.AspNetCore.Components.IntegrationTests.Components.Overflow;

[Collection(StartServerCollection.Name)]
public class FluentOverflowTests : FluentPlaywrightBaseTest
{
    public FluentOverflowTests(ITestOutputHelper output, StartServerFixture server)
        : base(output, server)
    {
    }

    [Theory]
    [InlineData("ltr", "ltr", false)]
    [InlineData("ltr", "rtl", false)]
    [InlineData("rtl", "ltr", false)]
    [InlineData("rtl", "rtl", false)]
    [InlineData("ltr", "ltr", true)]
    [InlineData("ltr", "rtl", true)]
    [InlineData("rtl", "ltr", true)]
    [InlineData("rtl", "rtl", true)]
    public async Task FluentOverflowPopup_LocalDirection_PositionsPopupIndependentlyOfDocument(string documentDirection, string direction, bool vertical)
    {
        var page = await WaitOpenPageAsync("/overflow/popup-scrolling", openDevTools: false, openHeadlessBrowser: true);
        await page.EvaluateAsync("""
            ({ documentDirection, direction, vertical }) => {
                document.documentElement.dir = documentDirection;
                const host = document.getElementById('scroll-overflow-popup');
                host.parentElement.dir = direction;
                host.setAttribute('orientation', vertical ? 'vertical' : 'horizontal');
                host.style.cssText = 'position:fixed;left:500px;top:200px;width:100px;height:30px';
                for (const item of host.querySelectorAll(':scope > span')) {
                    item.style.height = '40px';
                }
            }
            """, new { documentDirection, direction, vertical });
        var host = page.Locator("#scroll-overflow-popup");
        var trigger = host.Locator("[slot='trigger']");
        var popup = host.Locator("[popover]");
        await Assertions.Expect(host.Locator("[target='count']")).ToHaveTextAsync("2");

        await trigger.ClickAsync();

        await Assertions.Expect(trigger).ToHaveAttributeAsync("aria-expanded", "true");
        await Assertions.Expect(popup).ToHaveCSSAsync("direction", direction);
        var triggerBounds = await trigger.BoundingBoxAsync();
        var popupBounds = await popup.BoundingBoxAsync();
        Assert.NotNull(triggerBounds);
        Assert.NotNull(popupBounds);
        if (vertical)
        {
            Assert.True(direction == "rtl"
                ? popupBounds.X + popupBounds.Width <= triggerBounds.X
                : popupBounds.X >= triggerBounds.X + triggerBounds.Width);
            return;
        }

        var alignmentOffset = direction == "rtl"
            ? popupBounds.X + popupBounds.Width - triggerBounds.X - triggerBounds.Width
            : popupBounds.X - triggerBounds.X;
        Assert.InRange(alignmentOffset, -1, 1);
        Assert.True(popupBounds.Y >= triggerBounds.Y + triggerBounds.Height);
    }

    [Theory]
    [InlineData("showPopup", 140, true)]
    [InlineData("togglePopup", 140, true)]
    [InlineData("showPopup", 400, false)]
    [InlineData("togglePopup", 400, false)]
    public async Task FluentOverflowPopup_OpeningBeforeInitialLayout_RespectsOverflow(string method, int width, bool shouldOpen)
    {
        var page = await WaitOpenPageAsync("/overflow/scheduling", openDevTools: false, openHeadlessBrowser: true);

        var opened = await page.EvaluateAsync<bool>("""
            ({ method, width }) => {
                const host = document.createElement('fluent-overflow-popup');
                host.id = 'initial-popup';
                host.className = 'fluent-overflow-popup';
                host.style.width = `${width}px`;
                host.innerHTML = `
                    <span style="width:80px;flex:none">First</span>
                    <span style="width:80px;flex:none">Second</span>
                    <button slot="trigger" popovertarget="initial-popup-menu" aria-expanded="false">
                        <span target="count"></span>
                    </button>
                    <div id="initial-popup-menu" slot="menu" popover><ul target="content"></ul></div>`;
                document.body.append(host);
                Microsoft.FluentUI.Blazor.Components.OverflowPopup[method](host.id);
                return host.querySelector('[popover]').matches(':popover-open');
            }
            """, new { method, width });

        Assert.Equal(shouldOpen, opened);
        await Assertions.Expect(page.Locator("#initial-popup > [slot='trigger']"))
            .ToHaveAttributeAsync("aria-expanded", shouldOpen ? "true" : "false");
    }

    [Fact]
    public async Task FluentOverflowPopup_ReconnectedAfterClosing_UpdatesExpandedState()
    {
        var page = await WaitOpenPageAsync("/overflow/popup-scrolling", openDevTools: false, openHeadlessBrowser: true);
        var host = page.Locator("#scroll-overflow-popup");
        var trigger = host.Locator("[slot='trigger']");
        var popup = host.Locator("[popover]");
        await Assertions.Expect(trigger).ToHaveAttributeAsync("aria-label", new Regex("^[1-9]"));
        await trigger.ClickAsync();
        await Assertions.Expect(trigger).ToHaveAttributeAsync("aria-expanded", "true");

        await host.EvaluateAsync("""
            async host => {
                const parent = host.parentNode;
                const nextSibling = host.nextSibling;
                host.remove();
                await new Promise(resolve => setTimeout(resolve, 30));
                parent.insertBefore(host, nextSibling);
            }
            """);

        Assert.False(await popup.EvaluateAsync<bool>("popup => popup.matches(':popover-open')"));
        await Assertions.Expect(trigger).ToHaveAttributeAsync("aria-expanded", "false");
    }

    [Theory]
    [InlineData(false, 5)]
    [InlineData(true, 4)]
    public async Task FluentOverflowPopup_ManyInstances_BatchesPageLayouts(bool vertical, int hiddenCount)
    {
        var page = await WaitOpenPageAsync("/overflow/scheduling", openDevTools: false, openHeadlessBrowser: true);
        var session = await page.Context.NewCDPSessionAsync(page);
        await session.SendAsync("Performance.enable");
        var initialLayouts = await GetLayoutCountAsync(session);

        await page.EvaluateAsync("""
            async vertical => {
                const container = document.createElement('div');
                container.id = 'popup-batch';
                for (let index = 0; index < 100; index++) {
                    const host = document.createElement('fluent-overflow-popup');
                    host.className = 'fluent-overflow-popup';
                    host.style.cssText = 'width:150px;height:150px;--fluent-overflow-gap:4px';
                    host.setAttribute('orientation', vertical ? 'vertical' : 'horizontal');
                    host.setAttribute('visible-on-load', 'false');
                    host.innerHTML = `
                        ${Array.from({ length: 6 }, (_, item) => `<span style="width:60px;height:40px">Item ${item}</span>`).join('')}
                        <button slot="trigger" style="width:32px;height:32px;padding:0;border:0"><span target="count"></span></button>
                        <div slot="menu" popover><ul target="content"></ul></div>`;
                    container.append(host);
                }
                document.body.append(container);
                await new Promise(resolve => requestAnimationFrame(() => requestAnimationFrame(resolve)));
            }
            """, vertical);

        var layoutCount = await GetLayoutCountAsync(session) - initialLayouts;
        Trace.WriteLine($"Page layouts for 100 popups: {layoutCount}");
        Assert.InRange(layoutCount, 1, 12);
        var hosts = page.Locator("#popup-batch > fluent-overflow-popup");
        await Assertions.Expect(hosts).ToHaveCountAsync(100);
        await Assertions.Expect(hosts.Locator("[target='count']"))
            .ToHaveTextAsync(Enumerable.Repeat(hiddenCount.ToString(CultureInfo.InvariantCulture), 100));
        await Assertions.Expect(hosts.Locator(":scope > span[hidden]")).ToHaveCountAsync(hiddenCount * 100);
        await Assertions.Expect(hosts.Locator("[overflow-entry]")).ToHaveCountAsync(hiddenCount * 100);
        await Assertions.Expect(hosts.First).ToHaveCSSAsync("visibility", "visible");

        await page.Locator("#popup-batch").EvaluateAsync("""
            container => {
                for (const host of container.children) {
                    host.style.width = '700px';
                    host.style.height = '700px';
                }
            }
            """);

        await Assertions.Expect(hosts.Locator(":scope > span[hidden]")).ToHaveCountAsync(0);
        await Assertions.Expect(hosts.Locator("[target='count']")).ToHaveTextAsync(Enumerable.Repeat("0", 100));
        await Assertions.Expect(hosts.Locator("[overflow-entry]")).ToHaveCountAsync(0);
        await Assertions.Expect(hosts.First.Locator("[slot='trigger']")).ToBeHiddenAsync();
    }

    [Fact]
    public async Task FluentOverflowPopup_DisconnectedBeforeLayout_PreservesOtherPendingInstances()
    {
        var page = await WaitOpenPageAsync("/overflow/scheduling", openDevTools: false, openHeadlessBrowser: true);
        await page.EvaluateAsync("""
            () => {
                const createPopup = id => {
                    const host = document.createElement('fluent-overflow-popup');
                    host.id = id;
                    host.className = 'fluent-overflow-popup';
                    host.style.width = '120px';
                    host.setAttribute('visible-on-load', 'false');
                    host.innerHTML = `
                        <span style="width:80px">First</span>
                        <span style="width:80px">Second</span>
                        <button slot="trigger"><span target="count"></span></button>`;
                    document.body.append(host);
                    return host;
                };
                const removed = createPopup('removed-popup');
                const remaining = createPopup('remaining-popup');
                removed.remove();
                document.body.append(removed);
                remaining.addEventListener('overflowchange', () => removed.remove(), { once: true });
                remaining.setAttribute('pre-overflow-count', '1');
            }
            """);

        await Assertions.Expect(page.Locator("#remaining-popup [target='count']")).ToHaveTextAsync("2");
        await Assertions.Expect(page.Locator("#remaining-popup")).ToHaveCSSAsync("visibility", "visible");
        await Assertions.Expect(page.Locator("#removed-popup")).ToHaveCountAsync(0);
        await page.Locator("#remaining-popup").EvaluateAsync("host => host.style.width = '400px'");
        await Assertions.Expect(page.Locator("#remaining-popup [target='count']")).ToHaveTextAsync("1");
    }

    private static async Task<double> GetLayoutCountAsync(ICDPSession session)
    {
        var result = await session.SendAsync("Performance.getMetrics");
        Assert.NotNull(result);
        return result.Value.GetProperty("metrics").EnumerateArray()
            .Single(metric => metric.GetProperty("name").GetString() == "LayoutCount")
            .GetProperty("value").GetDouble();
    }

    [Theory]
    [InlineData(1280, 800)]
    [InlineData(390, 844)]
    public async Task FluentOverflowPopup_AnchorNavigation_KeepsHeaderVisible(int width, int height)
    {
        var page = await WaitOpenPageAsync("/overflow/popup-scrolling", openDevTools: false);
        await page.SetViewportSizeAsync(width, height);
        var header = page.Locator("[area='header']");
        var initialHeaderBounds = await header.BoundingBoxAsync();
        var trigger = page.Locator("#scroll-overflow-popup > [slot='trigger']");
        await Assertions.Expect(trigger).ToHaveAttributeAsync("aria-label", new Regex("^[1-9]"));

        await page.GetByTestId("popup-section-link").ClickAsync();

        var headerBounds = await header.BoundingBoxAsync();
        Assert.NotNull(initialHeaderBounds);
        Assert.NotNull(headerBounds);
        Assert.Equal(initialHeaderBounds.Y, headerBounds.Y);
        Assert.True(await page.Locator("[area='content']").EvaluateAsync<bool>("element => element.scrollTop > 0"));
        Assert.True(await page.EvaluateAsync<bool>("document.documentElement.scrollHeight <= document.documentElement.clientHeight"));

        await trigger.ClickAsync();
        await Assertions.Expect(page.Locator("[overflow-status]")).ToContainTextAsync("Second item");
        Assert.True(await page.EvaluateAsync<bool>("document.documentElement.scrollHeight <= document.documentElement.clientHeight"));
    }

    [Theory]
    [InlineData(1280, 800)]
    [InlineData(390, 844)]
    public async Task FluentOverflow_Resize_UpdatesHiddenItemsAndPayload(int width, int height)
    {
        var page = await WaitOpenPageAsync("/overflow/scheduling", openDevTools: false);
        await page.SetViewportSizeAsync(width, height);

        await page.GetByTestId("render-overflows").ClickAsync();

        var overflows = page.Locator("fluent-overflow.test-overflow");
        var firstOverflow = page.Locator("#test-overflow-0");
        await Assertions.Expect(overflows).ToHaveCountAsync(220);
        await Assertions.Expect(firstOverflow).ToHaveCSSAsync("visibility", "visible");
        await Assertions.Expect(firstOverflow).ToHaveAttributeAsync("data-event-count", new Regex("^[1-9]"));

        Assert.True(await firstOverflow.EvaluateAsync<bool>("element => !!element.shadowRoot"));
        await Assertions.Expect(firstOverflow).ToHaveAttributeAsync("visible-on-load", "false");
        await Assertions.Expect(firstOverflow.Locator("[slot='trigger']")).ToBeHiddenAsync();
        var normalOverflowCount = await GetIntAttributeAsync(firstOverflow, "data-overflow-count");
        var normalPayloadCount = await GetIntAttributeAsync(firstOverflow, "data-payload-count");
        Assert.Equal(normalOverflowCount, normalPayloadCount);
        await Assertions.Expect(firstOverflow.Locator(".overflow-indicator"))
            .ToHaveTextAsync($"+{normalOverflowCount}");

        await page.GetByTestId("narrow-first").ClickAsync();
        await Assertions.Expect(firstOverflow).ToHaveClassAsync(new Regex("narrow"));
        await Assertions.Expect(firstOverflow)
            .Not.ToHaveAttributeAsync("data-overflow-count", normalOverflowCount.ToString(CultureInfo.InvariantCulture));

        var narrowOverflowCount = await GetIntAttributeAsync(firstOverflow, "data-overflow-count");
        var narrowPayloadCount = await GetIntAttributeAsync(firstOverflow, "data-payload-count");
        Assert.True(narrowOverflowCount > normalOverflowCount);
        Assert.True(narrowOverflowCount > 3);
        Assert.Equal(narrowOverflowCount, narrowPayloadCount);
        await Assertions.Expect(firstOverflow.Locator(".managed-item[hidden]"))
            .ToHaveCountAsync(narrowOverflowCount);
        await Assertions.Expect(firstOverflow.Locator("[slot='trigger']")).ToBeVisibleAsync();
        await Assertions.Expect(firstOverflow.Locator(".overflow-indicator"))
            .ToHaveTextAsync($"+{narrowOverflowCount}");

        await page.GetByTestId("restore-first").ClickAsync();
        await Assertions.Expect(firstOverflow)
            .ToHaveAttributeAsync("data-overflow-count", normalOverflowCount.ToString(CultureInfo.InvariantCulture));
        await Assertions.Expect(firstOverflow.Locator(".managed-item[hidden]")).ToHaveCountAsync(0);
        await Assertions.Expect(firstOverflow.Locator("[slot='trigger']")).ToBeHiddenAsync();

        await Assertions.Expect(page.Locator(".managed-item"))
            .ToHaveCountAsync(220 * 6);
    }

    private static async Task<int> GetIntAttributeAsync(ILocator locator, string name)
    {
        var value = await locator.GetAttributeAsync(name);
        return int.Parse(value!, CultureInfo.InvariantCulture);
    }

    [Fact]
    public async Task FluentOverflow_ConstrainedFixedItem_UsesRenderedSize()
    {
        var page = await WaitOpenPageAsync("/overflow/consumers", openDevTools: false);
        var host = page.Locator("#constrained-overflow");
        var fixedItem = host.Locator("#constrained-fixed-item");

        await Assertions.Expect(host).ToHaveAttributeAsync("data-overflow-count", "0");
        Assert.True(await fixedItem.EvaluateAsync<bool>(
            "item => item.scrollWidth > item.getBoundingClientRect().width"));
        await Assertions.Expect(host.Locator(".constrained-item[hidden]")).ToHaveCountAsync(0);
        await Assertions.Expect(host.Locator("[slot='trigger']")).ToBeHiddenAsync();
    }

    [Fact]
    public async Task FluentOverflow_Tabs_PreservesKeyboardSelectionAndDisposal()
    {
        var page = await WaitOpenPageAsync("/overflow/consumers", openDevTools: false);
        var tabList = page.Locator("#overflow-tabs-tablist");
        var more = page.Locator("#overflow-tabs-more");
        await Assertions.Expect(more).ToBeVisibleAsync();
        await page.WaitForFunctionAsync("() => document.querySelectorAll('#overflow-tabs-tablist fluent-tab[hidden]').length > 0");
        var lastVisibleTab = tabList.Locator("fluent-tab:not([hidden])").Last;
        await lastVisibleTab.FocusAsync();
        await lastVisibleTab.PressAsync("ArrowRight");
        await Assertions.Expect(more).ToBeFocusedAsync();
        await more.PressAsync("ArrowLeft");
        await Assertions.Expect(lastVisibleTab).ToBeFocusedAsync();

        await more.ClickAsync();
        await page.Locator("#overflow-tabs-overflow-menu fluent-menu-item").Last.ClickAsync();
        await Assertions.Expect(tabList).ToHaveAttributeAsync("activeid", "tab-7");
        await Assertions.Expect(page.Locator("#tab-7")).ToBeVisibleAsync();

        await page.GetByTestId("toggle-tabs").ClickAsync();
        await Assertions.Expect(tabList.Locator("fluent-tab[hidden]")).ToHaveCountAsync(0);
        await Assertions.Expect(page.Locator("#overflow-tabs-more")).ToHaveCountAsync(0);
        await page.GetByTestId("toggle-tabs").ClickAsync();
        await Assertions.Expect(more).ToBeVisibleAsync();
        await Assertions.Expect(tabList.Locator("fluent-tab[aria-selected='true']")).ToBeVisibleAsync();
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task FluentOverflow_AppBar_UpdatesCompleteMenuAndRestoresItems(bool vertical)
    {
        var page = await WaitOpenPageAsync("/overflow/consumers", openDevTools: false);
        if (vertical)
        {
            await page.GetByTestId("rotate-appbar").ClickAsync();
        }

        var host = page.Locator("#overflow-appbar-overflow");
        await page.WaitForFunctionAsync("() => document.querySelectorAll('#overflow-appbar-overflow > .fluent-appbar-item[hidden]').length > 25");
        var hiddenCount = await host.Locator(":scope > .fluent-appbar-item[hidden]").CountAsync();
        var trigger = host.Locator("[slot='trigger']");
        var popoverItems = page.Locator("#overflow-appbar fluent-popover-b .fluent-appbar-item");
        await Assertions.Expect(trigger).ToBeVisibleAsync();
        await Assertions.Expect(trigger).ToHaveCSSAsync("border-radius", "0px");
        await Assertions.Expect(trigger).ToHaveAttributeAsync("aria-expanded", "false");

        await trigger.FocusAsync();
        await trigger.PressAsync("Enter");
        await Assertions.Expect(trigger).ToHaveAttributeAsync("aria-expanded", "true");
        await Assertions.Expect(popoverItems)
            .ToHaveCountAsync(hiddenCount);

        await trigger.PressAsync("Enter");
        await Assertions.Expect(trigger).ToHaveAttributeAsync("aria-expanded", "false");

        await trigger.PressAsync("Space");
        await Assertions.Expect(trigger).ToHaveAttributeAsync("aria-expanded", "true");
        await Assertions.Expect(popoverItems)
            .ToHaveCountAsync(hiddenCount);

        await page.GetByTestId("expand-appbar").ClickAsync();
        await Assertions.Expect(host.Locator(":scope > .fluent-appbar-item[hidden]")).ToHaveCountAsync(0);
        await Assertions.Expect(trigger).ToBeHiddenAsync();
        await Assertions.Expect(trigger).ToHaveAttributeAsync("aria-expanded", "false");
        await Assertions.Expect(page.Locator("#overflow-appbar fluent-popover-b")).ToHaveCountAsync(0);
    }

    [Fact]
    public async Task FluentOverflow_SelectorAndBehaviors_PreserveFixedItemsAndCustomTrigger()
    {
        var page = await WaitOpenPageAsync("/overflow/consumers", openDevTools: false);
        var host = page.Locator("#behavior-overflow");
        await page.WaitForFunctionAsync("() => document.querySelectorAll('#behavior-overflow > .managed[hidden]').length > 0");
        var hiddenCount = await host.Locator(".managed[hidden]").CountAsync();
        await Assertions.Expect(host.Locator("#fixed-item")).ToBeVisibleAsync();
        await Assertions.Expect(host.Locator("#ellipsis-item")).Not.ToHaveAttributeAsync("hidden", "");
        await Assertions.Expect(host.Locator("#unmanaged-item")).ToBeVisibleAsync();
        await Assertions.Expect(host.Locator("#custom-count")).ToHaveTextAsync($"+{hiddenCount}");
        await host.Locator("[slot='trigger']").HoverAsync();
        await Assertions.Expect(page.Locator("fluent-tooltip[anchor='behavior-overflow-more']")).ToContainTextAsync("Item 5");
    }

    [Fact]
    public async Task FluentOverflow_EllipsisBehavior_OverflowsRegularItemsBeforeShrinking()
    {
        var page = await WaitOpenPageAsync("/overflow/consumers", openDevTools: false);
        var host = page.Locator("#priority-overflow");
        var ellipsisItems = host.Locator(".priority-ellipsis");

        await Assertions.Expect(host.Locator(".priority-badge[hidden]")).ToHaveCountAsync(2);
        var initialWidths = await ellipsisItems.EvaluateAllAsync<double[]>(
            "items => items.map(item => item.getBoundingClientRect().width)");
        Assert.All(initialWidths, width => Assert.InRange(width, 79, 81));

        await host.Locator("[slot='trigger']").HoverAsync();
        var tooltip = page.Locator("fluent-tooltip[anchor='priority-overflow-more']");
        await Assertions.Expect(tooltip).ToContainTextAsync("Badge 2");
        await Assertions.Expect(tooltip).ToContainTextAsync("Badge 3");

        await host.EvaluateAsync("element => element.style.width = '170px'");
        await Assertions.Expect(host.Locator(".priority-badge[hidden]")).ToHaveCountAsync(3);
        var narrowedWidths = await ellipsisItems.EvaluateAllAsync<double[]>(
            "items => items.map(item => item.getBoundingClientRect().width)");
        Assert.All(narrowedWidths, width => Assert.True(width < 79));
    }

    [Theory]
    [InlineData(1280, 800)]
    [InlineData(390, 844)]
    public async Task FluentOverflow_RenderLimit_ReservesTriggerAndExposesOmittedItems(int width, int height)
    {
        var page = await WaitOpenPageAsync("/overflow/consumers", openDevTools: false);
        await page.SetViewportSizeAsync(width, height);
        var host = page.Locator("#bounded-overflow");
        await Assertions.Expect(host.Locator(".bounded-item")).ToHaveCountAsync(10);
        await Assertions.Expect(page.Locator(".bounded-popup-item")).ToHaveCountAsync(0);
        await Assertions.Expect(host.Locator("[slot='trigger']")).ToBeVisibleAsync();
        await Assertions.Expect(host.Locator(".bounded-item[hidden]")).ToHaveCountAsync(1);
        await Assertions.Expect(page.Locator("#bounded-count")).ToHaveTextAsync("91");

        await host.EvaluateAsync("element => element.style.width = '700px'");
        await Assertions.Expect(host.Locator(".bounded-item[hidden]")).ToHaveCountAsync(0);
        await Assertions.Expect(page.Locator("#bounded-count")).ToHaveTextAsync("90");
        await Assertions.Expect(host.Locator("[slot='trigger']")).ToBeVisibleAsync();

        await page.GetByTestId("resize-bounded").ClickAsync();
        await Assertions.Expect(host.Locator(".bounded-item[hidden]")).ToHaveCountAsync(7);
        await Assertions.Expect(page.Locator("#bounded-count")).ToHaveTextAsync("97");
        var trigger = host.Locator("[slot='trigger']");
        var popup = page.Locator("fluent-popover-b[anchor-id='bounded-overflow-more'] [part='dialog']");
        await trigger.ClickAsync();
        await Assertions.Expect(popup).ToBeVisibleAsync();
        await Assertions.Expect(page.Locator(".bounded-popup-item")).ToHaveCountAsync(97);
        await Assertions.Expect(page.Locator(".bounded-popup-item").Last).ToHaveTextAsync("99");
        await Assertions.Expect(host.Locator(".bounded-item")).ToHaveCountAsync(10);

        await page.Keyboard.PressAsync("Escape");
        await Assertions.Expect(popup).ToBeHiddenAsync();
        await Assertions.Expect(page.Locator(".bounded-popup-item")).ToHaveCountAsync(0);
        await trigger.FocusAsync();
        await trigger.PressAsync("Enter");
        await Assertions.Expect(popup).ToBeVisibleAsync();
        await trigger.ClickAsync();
        await Assertions.Expect(popup).ToBeHiddenAsync();
    }
}
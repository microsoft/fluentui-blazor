// ------------------------------------------------------------------------
// This file is licensed to you under the MIT License.
// ------------------------------------------------------------------------

using Microsoft.FluentUI.AspNetCore.Components.IntegrationTests.WebServer;
using Microsoft.Playwright;
using Xunit;

namespace Microsoft.FluentUI.AspNetCore.Components.IntegrationTests.Components.DateTime;

public class FluentDatePickerTests : FluentPlaywrightBaseTest
{
    public FluentDatePickerTests(ITestOutputHelper output, StartServerFixture server)
        : base(output, server)
    {
    }

    [Fact]
    public async Task FluentDatePicker_OpenedWithoutSelection_FocusesToday()
    {
        var page = await WaitOpenPageAsync("/issues/5592");
        var section = page.Locator("#standalone");
        var input = section.GetByRole(AriaRole.Textbox, new() { Name = "Date" });
        await input.ClearAsync();
        await input.PressAsync("Tab");
        await Assertions.Expect(page.Locator("#date-value")).ToHaveTextAsync("null");

        await page.Keyboard.PressAsync("Enter");
        await Assertions.Expect(section.Locator(".day[today]")).ToBeFocusedAsync();
    }

    [Fact]
    public async Task FluentDatePicker_OpenedByKeyboard_FocusesSelectedDateAndPreservesNavigatedMonth()
    {
        var page = await WaitOpenPageAsync("/issues/5592");
        var trigger = page.Locator("#standalone").GetByRole(AriaRole.Button, new() { Name = "Show date picker" });
        var calendar = page.Locator("#standalone .fluent-calendar");
        var selected = calendar.Locator(".day[selected]");

        await trigger.PressAsync("Enter");
        await Assertions.Expect(selected).ToBeFocusedAsync();

        await calendar.Locator(".next").ClickAsync();
        await Assertions.Expect(selected).ToHaveCountAsync(0);
        await page.Keyboard.PressAsync("Escape");
        await Assertions.Expect(page.Locator("#standalone fluent-popover-b[anchor-id='date']")).ToHaveAttributeAsync("opened", "false");

        await trigger.PressAsync("Space");
        await Assertions.Expect(calendar.Locator(".day[value='2026-02-01']")).ToBeVisibleAsync();
        var today = calendar.Locator(".day[today]");
        var expectedFocus = await today.IsVisibleAsync() ? today : calendar.Locator(".day[tabindex='0']").First;
        await Assertions.Expect(expectedFocus).ToBeFocusedAsync();
    }
}

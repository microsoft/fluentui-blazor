// ------------------------------------------------------------------------
// This file is licensed to you under the MIT License.
// ------------------------------------------------------------------------

using Microsoft.FluentUI.AspNetCore.Components.IntegrationTests.WebServer;
using Microsoft.Playwright;
using Xunit;

namespace Microsoft.FluentUI.AspNetCore.Components.IntegrationTests.Components.ColorPicker;

public class FluentColorPickerInputTests : FluentPlaywrightBaseTest
{
    public FluentColorPickerInputTests(ITestOutputHelper output, StartServerFixture server)
        : base(output, server)
    {
    }

    [Theory]
    [InlineData("SwatchPalette", "Enter", "#EE9A9A")]
    [InlineData("ColorWheel", "Space", "#3366CC")]
    public async Task Palette_ArrowKeys_AllowNavigationBeforeConfirmation(string view, string confirm, string expected)
    {
        var page = await WaitOpenPageAsync($"/color-picker-input-keyboard/{view}");
        var picker = page.Locator(".fluent-color-picker");
        var colors = picker.GetByRole(AriaRole.Radio);

        await page.GetByRole(AriaRole.Button).PressAsync("Enter");
        await Assertions.Expect(colors.First).ToBeFocusedAsync();
        await page.Keyboard.PressAsync("ArrowRight");
        await Assertions.Expect(colors.Nth(1)).ToBeFocusedAsync();
        await page.Keyboard.PressAsync("ArrowRight");
        await Assertions.Expect(colors.Nth(2)).ToBeFocusedAsync();
        await page.Keyboard.PressAsync(confirm);
        await Assertions.Expect(picker).ToBeHiddenAsync();
        await Assertions.Expect(page.Locator("#color")).ToHaveTextAsync(expected);
        await page.GetByRole(AriaRole.Button).PressAsync("Enter");
        await Assertions.Expect(colors.Nth(2)).ToBeFocusedAsync();
    }

    [Fact]
    public async Task HsvSquare_OpenedWithKeyboard_ArrowsAdjustColorAndHue()
    {
        var page = await WaitOpenPageAsync("/color-picker-input-keyboard/HsvSquare");
        await page.GetByRole(AriaRole.Button).PressAsync("Enter");
        await Assertions.Expect(page.Locator("[part=canvas]")).ToBeFocusedAsync();
        await page.Keyboard.PressAsync("ArrowLeft");
        await Assertions.Expect(page.Locator("#color")).Not.ToHaveTextAsync("#FF0000");
        await page.Keyboard.PressAsync("Tab");
        var hue = page.Locator("[part=hue-bar]");
        await Assertions.Expect(hue).ToBeFocusedAsync();
        await page.Keyboard.PressAsync("ArrowDown");
        await Assertions.Expect(hue).ToHaveAttributeAsync("aria-valuenow", "1");
    }
}

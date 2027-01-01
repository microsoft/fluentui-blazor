// ------------------------------------------------------------------------
// This file is licensed to you under the MIT License.
// ------------------------------------------------------------------------

using Microsoft.FluentUI.AspNetCore.Components.IntegrationTests.WebServer;
using Microsoft.Playwright;
using Xunit;

namespace Microsoft.FluentUI.AspNetCore.Components.IntegrationTests.Components.List;

public class FluentAutocompleteTests : FluentPlaywrightBaseTest
{
    public FluentAutocompleteTests(ITestOutputHelper output, StartServerFixture server)
        : base(output, server)
    {
    }

    // Regression test for https://github.com/microsoft/fluentui-blazor/issues/5558:
    // after a filter with no matches, when the matching options return, the first
    // option must regain the "hovered" attribute so Enter selects it.
    // No selection event is triggered manually: the test only types and presses keys.
    [Fact]
    public async Task FluentAutocomplete_FilterNoMatchThenMatch_EnterSelectsFirstOption()
    {
        // Arrange
        var page = await WaitOpenPageAsync("/list/autocomplete/keyboard-selection");
        var popover = page.Locator("fluent-popover-b");
        var options = page.Locator("fluent-popover-b fluent-option:not([disabled])");

        // Act - Type a character that returns multiple matching options
        // ("Apple", "Apricot" and "Avocado")
        await page.Locator("fluent-text-input").ClickAsync();
        await page.Keyboard.TypeAsync("A");

        // Assert - The matching options are displayed and the first enabled
        // option has the "hovered" attribute
        await Assertions.Expect(options).ToHaveCountAsync(3);
        await page.EvaluateAsync("() => Microsoft.FluentUI.Blazor.Components.ListBoxContainer.ensureReady(document.querySelector('.fluent-listbox').id)");
        await Assertions.Expect(options.First).ToHaveAttributeAsync("hovered", "");

        // Act - Type another character that produces no results
        await page.Keyboard.TypeAsync("z");

        // Assert - No options are displayed and the popover stays open
        await Assertions.Expect(options).ToHaveCountAsync(0);
        await Assertions.Expect(popover).ToHaveAttributeAsync("opened", "true");

        // Act - Press Backspace and wait for the matching options to reappear
        await page.Keyboard.PressAsync("Backspace");

        // Assert - The matching options are displayed again and the first enabled
        // option has regained the "hovered" attribute
        await Assertions.Expect(options).ToHaveCountAsync(3);
        await page.EvaluateAsync("() => Microsoft.FluentUI.Blazor.Components.ListBoxContainer.ensureReady(document.querySelector('.fluent-listbox').id)");
        await Assertions.Expect(options.First).ToHaveAttributeAsync("hovered", "");

        // Act - Press Enter
        await page.Keyboard.PressAsync("Enter");

        // Assert - The first option ("Apple") is selected and the popover is closed
        await Assertions.Expect(page.GetByTestId("selected-items")).ToHaveTextAsync("Apple");
        await Assertions.Expect(popover).ToHaveAttributeAsync("opened", "false");
    }

    [Fact(Skip = "Playwright is optional for the moment. This test will fail.")]
    public async Task FluentAutocomplete_OnChangeAfter()
    {
        // Arrange
        var page = await WaitOpenPageAsync("/list/autocomplete/onchange-after");

        try
        {
            // Act
            await page.ClickAsync("fluent-text-input");
            await page.ClickAsync("fluent-option");

            // Assert
            await Assertions.Expect(page.GetByTestId("current-value"))
                            .ToContainTextAsync("1");
        }
        finally
        {
            await page.ScreenshotAsync(new()
            {
                Path = $"{Server.ScreenshotsFolder}FluentAutocomplete_OnChangeAfter.png"
            });
        }
    }
}


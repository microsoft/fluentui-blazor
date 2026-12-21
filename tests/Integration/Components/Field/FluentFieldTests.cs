// ------------------------------------------------------------------------
// This file is licensed to you under the MIT License.
// ------------------------------------------------------------------------

using Microsoft.FluentUI.AspNetCore.Components.IntegrationTests.WebServer;
using Microsoft.Playwright;
using Xunit;

namespace Microsoft.FluentUI.AspNetCore.Components.IntegrationTests.Components.Field;

public class FluentFieldTests(ITestOutputHelper output, StartServerFixture server) : FluentPlaywrightBaseTest(output, server)
{
    [Theory]
    [InlineData("chromium")]
    [InlineData("webkit")]
    public async Task FluentField_InvalidSubmit_DescribesFocusTargetsAndClearsErrorsAsync(string browser)
    {
        var page = await WaitOpenPageAsync("/field/messages", browser);
        var name = page.Locator("#name input");
        var record = page.Locator("#record button[slot='control']");
        var monday = page.Locator("#monday");
        var tuesday = page.Locator("#tuesday");
        var external = page.Locator("#external");

        await Assertions.Expect(external).ToHaveAttributeAsync("aria-invalid", "true");
        await Assertions.Expect(record).ToHaveAccessibleDescriptionAsync("Choose a record");
        await Assertions.Expect(record).Not.ToHaveAttributeAsync("aria-invalid", "true");

        for (var attempt = 0; attempt < 2; attempt++)
        {
            await page.GetByText("Save").ClickAsync();
            await Assertions.Expect(name).ToHaveAttributeAsync("aria-invalid", "true");
            // Playwright's description matcher only follows ID references, not shadow DOM element references.
            Assert.Equal("Enter a name", await name.EvaluateAsync<string>("input => input.ariaDescribedByElements[0]?.textContent.trim()"));
            await Assertions.Expect(record).ToHaveAccessibleDescriptionAsync("Choose a record");
            await Assertions.Expect(monday).ToHaveAccessibleDescriptionAsync("Weekday Choose a day");
            await Assertions.Expect(record).ToHaveAttributeAsync("aria-invalid", "true");
            await Assertions.Expect(monday).ToHaveAttributeAsync("aria-invalid", "true");
        }

        await page.GetByText("Add Tuesday").ClickAsync();
        await Assertions.Expect(external).ToHaveAccessibleDescriptionAsync("Another error");
        await Assertions.Expect(tuesday).ToHaveAccessibleDescriptionAsync("Tuesday only Choose a day");
        await Assertions.Expect(tuesday).ToHaveAttributeAsync("aria-invalid", "true");

        await name.FillAsync("Sam");
        await page.GetByText("Clear").ClickAsync();
        await Assertions.Expect(monday).ToHaveAccessibleDescriptionAsync("Weekday");
        await Assertions.Expect(name).Not.ToHaveAttributeAsync("aria-invalid", "true");
        Assert.True(await name.EvaluateAsync<bool>("input => !input.ariaDescribedByElements?.length"));
        await Assertions.Expect(record).ToHaveAccessibleDescriptionAsync("Choose a record");
        await Assertions.Expect(record).Not.ToHaveAttributeAsync("aria-invalid", "true");
        await Assertions.Expect(monday).Not.ToHaveAttributeAsync("aria-invalid", "true");
        await Assertions.Expect(tuesday).ToHaveAccessibleDescriptionAsync("Tuesday only");
        await Assertions.Expect(tuesday).ToHaveAttributeAsync("aria-invalid", "true");
        await Assertions.Expect(external).ToHaveAccessibleDescriptionAsync("");
        await Assertions.Expect(external).ToHaveAttributeAsync("aria-invalid", "true");
    }
}

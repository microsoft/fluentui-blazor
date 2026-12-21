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
        await ExpectDescriptionsAsync(record, "Choose a record");
        await Assertions.Expect(record).Not.ToHaveAttributeAsync("aria-invalid", "true");

        for (var attempt = 0; attempt < 2; attempt++)
        {
            await page.GetByText("Save").ClickAsync();
            await Assertions.Expect(name).ToHaveAttributeAsync("aria-invalid", "true");
            await ExpectDescriptionsAsync(name, "Enter a name");
            await ExpectDescriptionsAsync(record, "Choose a record");
            await ExpectDescriptionsAsync(monday, "Weekday", "Choose a day");
            await Assertions.Expect(record).ToHaveAttributeAsync("aria-invalid", "true");
            await Assertions.Expect(monday).ToHaveAttributeAsync("aria-invalid", "true");
        }

        await page.GetByText("Add Tuesday").ClickAsync();
        await ExpectDescriptionsAsync(external, "Another error");
        await ExpectDescriptionsAsync(tuesday, "Tuesday only", "Choose a day");
        await Assertions.Expect(tuesday).ToHaveAttributeAsync("aria-invalid", "true");

        if (browser == "chromium")
        {
            var session = await page.Context.NewCDPSessionAsync(page);
            var tree = await session.SendAsync("Accessibility.getFullAXTree");
            Assert.NotNull(tree);
            var descriptions = tree.Value.GetProperty("nodes").EnumerateArray()
                .Where(node => node.TryGetProperty("description", out _))
                .Select(node => node.GetProperty("description").GetProperty("value").GetString())
                .ToArray();
            Assert.Contains("Weekday Choose a day", descriptions);
            Assert.Contains("Tuesday only Choose a day", descriptions);
            Assert.Contains("Choose a record", descriptions);
            Assert.Contains("Enter a name", descriptions);
            await session.DetachAsync();
        }

        await name.FillAsync("Sam");
        await page.GetByText("Clear").ClickAsync();
        await Assertions.Expect(monday).ToHaveAccessibleDescriptionAsync("Weekday");
        await Assertions.Expect(monday).ToHaveAttributeAsync("aria-describedby", "hint");
        await Assertions.Expect(name).Not.ToHaveAttributeAsync("aria-invalid", "true");
        Assert.True(await name.EvaluateAsync<bool>("input => !input.ariaDescribedByElements?.length"));
        await ExpectDescriptionsAsync(record, "Choose a record");
        await Assertions.Expect(record).Not.ToHaveAttributeAsync("aria-invalid", "true");
        await Assertions.Expect(monday).Not.ToHaveAttributeAsync("aria-invalid", "true");
        await ExpectDescriptionsAsync(tuesday, "Tuesday only");
        await Assertions.Expect(tuesday).ToHaveAttributeAsync("aria-invalid", "true");
        await Assertions.Expect(external).ToHaveAccessibleDescriptionAsync("");
        Assert.True(await external.EvaluateAsync<bool>("input => !input.ariaDescribedByElements?.length"));
        await Assertions.Expect(external).ToHaveAttributeAsync("aria-invalid", "true");
    }

    // Playwright's description matcher only follows ID references, not ariaDescribedByElements.
    private static async Task ExpectDescriptionsAsync(ILocator target, params string[] expected)
    {
        await using var element = await target.ElementHandleAsync();
        await target.Page.WaitForFunctionAsync("""
            ([target, expected]) => target.ariaDescribedByElements?.length === expected.length
                && target.ariaDescribedByElements.every((element, index) =>
                    element.isConnected && element.textContent.trim() === expected[index])
            """, new object[] { element, expected });
    }
}

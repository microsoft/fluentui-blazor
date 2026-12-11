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


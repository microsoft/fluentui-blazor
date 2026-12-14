// ------------------------------------------------------------------------
// This file is licensed to you under the MIT License.
// ------------------------------------------------------------------------

using Microsoft.FluentUI.AspNetCore.Components.IntegrationTests.WebServer;
using Microsoft.Playwright;
using Xunit;

namespace Microsoft.FluentUI.AspNetCore.Components.IntegrationTests.Components.Button;

public class FluentButtonTests : FluentPlaywrightBaseTest
{
    public FluentButtonTests(ITestOutputHelper output, StartServerFixture server)
        : base(output, server)
    {
    }

    [Fact(Skip = "Playwright is optional for the moment")]
    public async Task FluentButton_IncrementCounter()
    {
        // Arrange
        var page = await WaitOpenPageAsync("/button/default");

        // Act
        await page.ClickAsync("fluent-button");

        // Assert
        await Assertions.Expect(page.GetByTestId("current-value"))
                        .ToContainTextAsync("1");

        await page.ScreenshotAsync(new()
        {
            Path = $"{Server.ScreenshotsFolder}FluentButton_IncrementCounter.png"
        });
    }
}


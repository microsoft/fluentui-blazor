// ------------------------------------------------------------------------
// This file is licensed to you under the MIT License.
// ------------------------------------------------------------------------

using Microsoft.FluentUI.AspNetCore.Components.IntegrationTests.WebServer;
using Xunit;
using Xunit.Abstractions;

namespace Microsoft.FluentUI.AspNetCore.Components.IntegrationTests.Components.TextInput;

[Collection(StartServerCollection.Name)]
public class FluentTextInputTests : FluentPlaywrightBaseTest
{
    public FluentTextInputTests(ITestOutputHelper output, StartServerFixture server)
        : base(output, server)
    {
    }

    [Theory]
    [InlineData("#phone-number", true)]
    [InlineData("#age", true)]
    [InlineData("#terms", true)]
    [InlineData("#choice", false)]
    public async Task FormControl_SetCustomValidity_EmptyMessage_ClearsCustomError(
        string selector, bool restoresNativeValidity)
    {
        var page = await WaitOpenPageAsync("/textinput/validity", openHeadlessBrowser: true);

        var customErrorCleared = await page.Locator(selector).EvaluateAsync<bool>(
            """
            (element, restoresNativeValidity) => {
                element.setCustomValidity('Invalid phone number');
                const errorSet = element.validity.customError
                    && element.validationMessage === 'Invalid phone number';
                element.setCustomValidity('');
                const customErrorCleared = !element.validity.customError;
                const nativeValidityRestored = !restoresNativeValidity
                    || (element.validity.valueMissing && element.validationMessage.length > 0);
                return errorSet && customErrorCleared && nativeValidityRestored;
            }
            """,
            restoresNativeValidity);

        Assert.True(customErrorCleared);
    }
}

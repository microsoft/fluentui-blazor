// ------------------------------------------------------------------------
// This file is licensed to you under the MIT License.
// ------------------------------------------------------------------------

using Microsoft.Extensions.Logging;
using Xunit;

namespace Microsoft.FluentUI.AspNetCore.Components.IntegrationTests.WebServer;

public class TestLogProviderTests(ITestOutputHelper output)
{
    [Fact]
    public void WriteTo_TestStart_ExcludesEarlierMessages()
    {
        using var provider = new TestLogProvider();
        var logger = provider.CreateLogger("Test");
        logger.LogInformation("Earlier test message");
        var startIndex = provider.MessageCount;
        logger.LogInformation("Current test message");

        provider.WriteTo(output, startIndex);

        Assert.DoesNotContain("Earlier test message", output.Output);
        Assert.Contains("Current test message", output.Output);
    }

    [Fact]
    public void WriteTo_OverlappingTests_PreservesIndependentStartIndices()
    {
        using var provider = new TestLogProvider();
        var logger = provider.CreateLogger("Test");
        var firstStartIndex = provider.MessageCount;
        logger.LogInformation("First test message");
        var secondStartIndex = provider.MessageCount;
        logger.LogInformation("Overlapping message");

        provider.WriteTo(output, secondStartIndex);

        Assert.DoesNotContain("First test message", output.Output);
        Assert.Contains("Overlapping message", output.Output);

        provider.WriteTo(output, firstStartIndex);

        Assert.Contains("First test message", output.Output);
        Assert.Contains("Overlapping message", output.Output);
    }
}

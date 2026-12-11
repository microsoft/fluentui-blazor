// ------------------------------------------------------------------------
// This file is licensed to you under the MIT License.
// ------------------------------------------------------------------------

using System.Text.Json;
using Microsoft.Playwright;

namespace Microsoft.FluentUI.AspNetCore.Components.IntegrationTests.WebServer;

internal sealed class JavaScriptCoverageCollector
{
    private readonly ICDPSession _session;
    private readonly string _outputDirectory;

    public static async Task<JavaScriptCoverageCollector> StartAsync(IPage page, string outputDirectory)
    {
        var session = await page.Context.NewCDPSessionAsync(page);
        await session.SendAsync("Debugger.enable");
        await session.SendAsync("Profiler.enable");
        await session.SendAsync("Profiler.startPreciseCoverage", new()
        {
            ["callCount"] = true,
            ["detailed"] = true
        });

        return new JavaScriptCoverageCollector(session, outputDirectory);
    }

    private JavaScriptCoverageCollector(ICDPSession session, string outputDirectory)
    {
        _session = session;
        _outputDirectory = outputDirectory;
    }

    public async Task SaveAsync()
    {
        try
        {
            var coverage = await _session.SendAsync("Profiler.takePreciseCoverage")
                ?? throw new InvalidOperationException("Chromium returned no JavaScript coverage.");
            var entries = new List<object>();

            foreach (var script in coverage.GetProperty("result").EnumerateArray())
            {
                var url = script.GetProperty("url").GetString();
                if (url is null ||
                    (!url.Contains("/_content/Microsoft.FluentUI.AspNetCore.Components/", StringComparison.Ordinal) &&
                     !url.Contains("/_content/Microsoft.FluentUI.AspNetCore.Components.Charts/", StringComparison.Ordinal)))
                {
                    continue;
                }

                var source = await _session.SendAsync("Debugger.getScriptSource", new()
                {
                    ["scriptId"] = script.GetProperty("scriptId").GetString()
                        ?? throw new InvalidOperationException($"Chromium returned no script ID for '{url}'.")
                }) ?? throw new InvalidOperationException($"Chromium returned no source for '{url}'.");

                entries.Add(new
                {
                    url,
                    source = source.GetProperty("scriptSource").GetString(),
                    functions = script.GetProperty("functions")
                });
            }

            Directory.CreateDirectory(_outputDirectory);
            var filename = Path.Combine(_outputDirectory, $"{Guid.NewGuid():N}.json");
            await File.WriteAllTextAsync(filename, JsonSerializer.Serialize(entries));
        }
        finally
        {
            await _session.DetachAsync();
        }
    }
}

# Integration tests using Playwright for .NET

These tests use xUnit v3 and Microsoft.Testing.Platform, like the other test
projects in the solution. The GitHub **Build and Test Core Lib** workflow builds
and runs them in Release on Ubuntu, installing Chromium, WebKit and their system
dependencies. Test results are published as an **Integration Tests** check; failed
runs also upload TRX reports and any screenshots as **IntegrationTestFailureDetails**.
Existing test skips remain unchanged.

The workflow resolves the Release output directory through MSBuild, so it follows
`ExampleNetVersion` without duplicating the target framework in its paths.

## Running the tests

Run these commands from the repository root with .NET SDK 10 or later:

```powershell
dotnet build tests\Integration\Components.IntegrationTests.csproj
.\tests\Integration\bin\Debug\net10.0\playwright.ps1 install chromium webkit
dotnet test --project tests\Integration\Components.IntegrationTests.csproj --no-build
```

Replace `net10.0` if `ExampleNetVersion` in `Directory.Build.props` changes.
On Linux build agents, add `--with-deps` to the Playwright install command.

Run selected tests or produce a TRX report:

```powershell
dotnet test --project tests\Integration\Components.IntegrationTests.csproj --no-build --filter-class "*FluentListboxTests"
dotnet test --project tests\Integration\Components.IntegrationTests.csproj --no-build --report-trx --results-directory .\TestResults
```

## Server, browsers and isolation

An assembly fixture starts one in-process Blazor server on an available loopback
port. Startup is awaited before any test runs; no external server process or
fixed port is required. The host uses HTTP without HTTPS redirection or a
development certificate.

The server explicitly uses the Development environment so static web assets
and Blazor interactivity work with every test runner, including VS Code Test
Explorer and `dotnet test --no-launch-profile`, without relying on a launch profile.

The fixture lazily launches one **headless** browser per requested engine.
Concurrent requests for the same engine reuse the same browser. Chromium is the
default; the dialog tests also exercise WebKit.

Every test owns its browser contexts. `WaitOpenPageAsync` opens a fresh context
and waits for the layout's `interactive-ready` marker, which is rendered only
after Blazor becomes interactive. Contexts are closed asynchronously when the
test finishes, isolating pages, cookies and storage without restarting the
shared browser. The assembly fixture closes the browsers and server at the end.
Screenshots are stored under the test output directory's `Screenshots` folder.

Server and browser logs are buffered instead of printed during successful tests.
When a test fails, its output includes shared server logs recorded since that
test started, that test's browser console messages and uncaught JavaScript
errors, alongside the assertion details. Server logs can also include activity
from tests running concurrently; earlier history is excluded.

Tests receive the assembly fixture through constructor injection; do not put
them all in one collection, which would serialize their execution:

```csharp
public class FluentExampleTests : FluentPlaywrightBaseTest
{
    public FluentExampleTests(ITestOutputHelper output, StartServerFixture server)
        : base(output, server)
    {
    }

    [Fact]
    public async Task FluentExample_Click_UpdatesCounter()
    {
        var page = await WaitOpenPageAsync("/button/default");

        await page.Locator("fluent-button").ClickAsync();

        await Assertions.Expect(page.GetByTestId("current-value")).ToHaveTextAsync("1");
    }
}
```

## Parallelism

`xunit.runner.json` enables parallel test classes with the conservative
scheduler and half the available CPU threads (`0.5x`, at least one).
Tests within a class remain sequential. This avoids starting all asynchronous
browser tests at once on smaller CI agents.

Override the limit for an agent with different CPU or memory constraints:

```powershell
dotnet test --project tests\Integration\Components.IntegrationTests.csproj --no-build --max-threads 2
```

## Synchronization

Use Playwright's retrying assertions for expected text, attributes, visibility
and popover state, or `WaitForFunctionAsync` for computed geometry. Do not wait
for a console message, use fixed sleeps to synchronize a test, or use
`NetworkIdle` with the persistent Blazor connection.

When dispatching synthetic listbox interactions directly from JavaScript, await
the existing `ListBoxContainer.ensureReady` promise first. Blazor interactivity
alone does not guarantee completion of a child component's asynchronous JS interop.

The listbox example deliberately simulates a slow callback with a delay.
Its `pending-change-count` output allows the test to await completion rather
than sleeping for a guessed duration.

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

## Local TypeScript coverage

From the repository root, run:

```powershell
.\tests\_StartTypeScriptCodeCoverage.ps1
.\tests\_StartTypeScriptCodeCoverage.ps1 -NoOpen -FilterClass '*FluentListboxTests','*FluentDonutChartTests'
```

Requires .NET SDK 10+, Node.js 22.18+ and the Playwright browsers installed as
described above. The script installs its isolated npm reporting dependencies on
first use. It builds in Debug, enabling TypeScript source maps and embedded source
content through MSBuild properties without changing the normal build settings.
The reporting adapter and its npm dependencies live in
`tests\Integration\TypeScriptCoverage`. PowerShell orchestrates the workflow;
`report.mjs` uses Monocart's Node.js API to map V8 coverage back to TypeScript,
merge the collected data and include untested files.

Coverage is collected only for Chromium, before navigation and until test
cleanup. WebKit tests still run normally, without V8 collection. The optional
`FLUENTUI_TS_COVERAGE_DIRECTORY` environment variable enables collection; the script
restores its previous value when finished. No individual test needs modification.

Each run writes to a new `tests\TestResults\TypeScript\<run>` directory, preventing
stale data from affecting the result. Its `Report` directory contains an
interactive `index.html`, `coverage-report.json`, Cobertura XML and `lcov.info`.
Source maps are resolved from the local build, so reporting works after the test
server stops. Dependencies, generated `BuildConstants.ts`, declaration files and
type-only modules are excluded. All other executable TypeScript files under
`src\Core.Scripts`, `src\Core`, `src\Charts.Scripts` and `src\Charts` are included,
with untested files at 0%. Filtered runs therefore show partial coverage of the
entire source inventory, not just the loaded scripts.

Available coverage is reported even when tests fail, but the script still fails.
Missing coverage or source maps also fail explicitly. This workflow does not
change the YAML, the .NET coverage report or its coverage threshold.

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

Before interacting with a listbox through Playwright or directly from JavaScript,
await the existing `ListBoxContainer.ensureReady` promise for that listbox first.
Blazor interactivity alone does not guarantee completion of a child component's
asynchronous JS interop.

The listbox example deliberately simulates a slow callback with a delay.
Its `pending-change-count` output allows the test to await completion rather
than sleeping for a guessed duration.

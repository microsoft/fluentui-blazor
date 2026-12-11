// ------------------------------------------------------------------------
// This file is licensed to you under the MIT License.
// ------------------------------------------------------------------------

using System.Collections.Concurrent;
using Microsoft.Extensions.Logging;
using Xunit;

namespace Microsoft.FluentUI.AspNetCore.Components.IntegrationTests.WebServer;

internal sealed class TestLogProvider : ILoggerProvider
{
    private readonly ConcurrentQueue<string> _messages = [];

    public int MessageCount => _messages.Count;

    public ILogger CreateLogger(string categoryName) => new BufferedLogger(categoryName, _messages);

    public void WriteTo(ITestOutputHelper output, int startIndex)
    {
        foreach (var message in _messages.Skip(startIndex))
        {
            output.WriteLine(message);
        }
    }

    public void Dispose()
    {
        _messages.Clear();
    }

    private sealed class BufferedLogger(string categoryName, ConcurrentQueue<string> messages) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => logLevel != LogLevel.None;

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            if (IsEnabled(logLevel))
            {
                var details = exception is null ? string.Empty : $"{Environment.NewLine}{exception}";
                messages.Enqueue($"{logLevel}: {categoryName}[{eventId.Id}]{Environment.NewLine}{formatter(state, exception)}{details}");
            }
        }
    }
}

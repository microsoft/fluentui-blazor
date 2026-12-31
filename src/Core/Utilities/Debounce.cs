// ------------------------------------------------------------------------
// This file is licensed to you under the MIT License.
// ------------------------------------------------------------------------

namespace Microsoft.FluentUI.AspNetCore.Components.Utilities;

/// <summary>
/// The DebounceTask dispatcher delays the invocation of an action until a predetermined interval has elapsed since the last call.
/// This ensures that the action is only invoked once after the calls have stopped for the specified duration.
/// </summary>
/// <example>
/// <code>
/// Debounce Debounce = new Debounce();
/// 
/// private async Task OnTextInput(ChangeEventArgs e)
/// {
///     await Debounce.RunAsync(400, async ct =>
///     {
///         InputValue = e.Value?.ToString() ?? string.Empty;
///
///         // Long processing task
///         // ...
///         
///         if (ct.IsCancellationRequested)
///         {
///             // ...
///         }
///     });
///
///     // The action has been completed successfully
///     if (Debounce.IsCompleted)
///     {
///         // ...
///     }
/// }
/// </code>
/// </example>
public class Debounce : IDisposable
{
#if NET9_0_OR_GREATER
    private readonly Lock _syncLock = new();
#else
    private readonly object _syncLock = new();
#endif
    private readonly TimeProvider _timeProvider;
    private volatile Run? _current;
    private volatile bool _isCompleted;
    private bool _disposedValue;

    /// <summary>
    /// Initializes a new instance of the <see cref="Debounce"/> class.
    /// </summary>
    public Debounce() : this(TimeProvider.System)
    {
    }

    /// <summary />
    internal Debounce(TimeProvider timeProvider)
    {
        _timeProvider = timeProvider;
    }

    /// <summary>
    /// Debounce the execution of asynchronous tasks.
    /// Ensures that a function is invoked only once within a specified interval, even if multiple invocations are requested.
    /// </summary>
    /// <remarks>
    /// Cancellation requested through <paramref name="cancellationToken"/> is suppressed.
    /// Other exceptions thrown by <paramref name="action"/> propagate to the caller.
    /// </remarks>
    /// <param name="milliseconds">The interval in milliseconds to wait before invoking the action.</param>
    /// <param name="action">The function that returns a Task to be invoked asynchronously.</param>
    /// <param name="cancellationToken">An optional CancellationToken.</param>
    /// <returns>A Task representing the asynchronous operation with minimal delay.</returns>
    public Task RunAsync(int milliseconds, Func<Task> action, CancellationToken cancellationToken = default)
    {
        return RunAsync(milliseconds, _ => action(), cancellationToken);
    }

    /// <summary>
    /// Debounce the execution of asynchronous tasks.
    /// Ensures that a function is invoked only once within a specified interval, even if multiple invocations are requested.
    /// </summary>
    /// <remarks>
    /// Cancellation requested through the debounce token or <paramref name="cancellationToken"/> is suppressed.
    /// Other exceptions thrown by <paramref name="action"/> propagate to the caller.
    /// </remarks>
    /// <param name="milliseconds">The interval in milliseconds to wait before invoking the action.</param>
    /// <param name="action">The function that returns a Task to be invoked asynchronously.</param>
    /// <param name="cancellationToken">An optional CancellationToken.</param>
    /// <returns>A Task representing the asynchronous operation with minimal delay.</returns>
    public async Task RunAsync(int milliseconds, Func<CancellationToken, Task> action, CancellationToken cancellationToken = default)
    {
        Run run;
        lock (_syncLock)
        {
            _isCompleted = false;
            if (_disposedValue)
            {
                return;
            }

            run = new Run(cancellationToken);
            if (_current is { } previous && previous.Cancellation.IsCompleted)
            {
                previous.Cancellation = previous.Source.CancelAsync();
            }

            _current = run;
        }

        using var source = run.Source;
        var token = source.Token;
        var completed = false;
        try
        {
            await Task.Delay(TimeSpan.FromMilliseconds(milliseconds), _timeProvider, token)
                .ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing | ConfigureAwaitOptions.ContinueOnCapturedContext);

            if (token.IsCancellationRequested)
            {
                return;
            }

            await action(token);
            completed = true;
        }
        catch (OperationCanceledException ex) when (
            (token.IsCancellationRequested && ex.CancellationToken == token) ||
            (cancellationToken.IsCancellationRequested && ex.CancellationToken == cancellationToken))
        {
            // Only suppress cancellation requested by this run or its parent.
        }
        finally
        {
            lock (_syncLock)
            {
                if (ReferenceEquals(_current, run))
                {
                    _isCompleted = completed && !token.IsCancellationRequested;
                    _current = null;
                }
            }

            // The superseded run waits for its own callbacks before disposing its source.
            await run.Cancellation.ConfigureAwait(false);
        }
    }

    /// <summary>
    /// Cancel the current debounced task.
    /// </summary>
    public void Cancel()
    {
        Run? current;
        TaskCompletionSource? cancelTcs = null;
        lock (_syncLock)
        {
            current = _current;
            if (current is not null && current.Cancellation.IsCompleted)
            {
                cancelTcs = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
                current.Cancellation = cancelTcs.Task;
            }
        }

        if (current is null || cancelTcs is null)
        {
            return;
        }

        try
        {
            current.Source.Cancel();
        }
        catch (ObjectDisposedException)
        {
            // The run finished between reading _current and calling Cancel.
        }
        finally
        {
            cancelTcs?.TrySetResult();
        }
    }

    /// <summary>
    /// Gets a value indicating whether the latest action completed successfully without cancellation.
    /// </summary>
    public bool IsCompleted => _isCompleted;

    /// <summary>
    /// Cancel the current debounced task (if running) and releases the Debounce object.
    /// </summary>
    /// <param name="disposing">true to release both managed and unmanaged resources; false to release only unmanaged resources.</param>
    protected virtual void Dispose(bool disposing)
    {
        lock (_syncLock)
        {
            if (_disposedValue)
            {
                return;
            }

            _disposedValue = true;
        }

        if (disposing)
        {
            Cancel();
        }
    }

    /// <summary>
    /// Cancel the current debounced task (if running) and releases the Debounce object.
    /// </summary>
    public void Dispose()
    {
        // Do not change this code. Put cleanup code in 'Dispose(bool disposing)' method
        Dispose(disposing: true);
        GC.SuppressFinalize(this);
    }

    private sealed class Run(CancellationToken parent)
    {
        public CancellationTokenSource Source { get; } = CancellationTokenSource.CreateLinkedTokenSource(parent);
        public Task Cancellation { get; set; } = Task.CompletedTask;
    }
}

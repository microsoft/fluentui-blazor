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
    private bool _isCompleted;
    private CancellationTokenSource? _cancellationTokenSource;
    private bool _disposedValue;
    private readonly TimeProvider _timeProvider;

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
    /// Cancellation caused by the debounce or linked <paramref name="cancellationToken"/> is suppressed;
    /// other exceptions thrown by <paramref name="action"/> propagate to the caller.
    /// </remarks>
    /// <param name="milliseconds">The interval in milliseconds to wait before invoking the action.</param>
    /// <param name="action">The function that returns a Task to be invoked asynchronously.</param>
    /// <param name="cancellationToken">An optional CancellationToken.</param>
    /// <returns>A Task representing the asynchronous operation with minimal delay.</returns>
    public Task RunAsync(int milliseconds, Func<Task> action, CancellationToken cancellationToken = default)
    {
        return RunAsync(milliseconds, async ct =>
        {
            await action.Invoke();
        }, cancellationToken);
    }

    /// <summary>
    /// Debounce the execution of asynchronous tasks.
    /// Ensures that a function is invoked only once within a specified interval, even if multiple invocations are requested.
    /// </summary>
    /// <remarks>
    /// Cancellation caused by the debounce or linked <paramref name="cancellationToken"/> is suppressed;
    /// other exceptions thrown by <paramref name="action"/> propagate to the caller.
    /// </remarks>
    /// <param name="milliseconds">The interval in milliseconds to wait before invoking the action.</param>
    /// <param name="action">The function that returns a Task to be invoked asynchronously.</param>
    /// <param name="cancellationToken">An optional CancellationToken.</param>
    /// <returns>A Task representing the asynchronous operation with minimal delay.</returns>
    public async Task RunAsync(int milliseconds, Func<CancellationToken, Task> action, CancellationToken cancellationToken = default)
    {
        if (!TryBeginRun(cancellationToken, out var localCts, out var localToken, out var previousCts))
        {
            return;
        }

        try
        {
            _ = CancelPreviousAsync(previousCts);

            if (Volatile.Read(ref _disposedValue))
            {
                await localCts.CancelAsync();
                return;
            }

            await Task.Delay(TimeSpan.FromMilliseconds(milliseconds), _timeProvider, localToken)
                .ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing | ConfigureAwaitOptions.ContinueOnCapturedContext);

            if (localToken.IsCancellationRequested)
            {
                return;
            }

            try
            {
                await action.Invoke(localToken);
                MarkCompletedIfCurrent(localCts, localToken);
            }
            catch (OperationCanceledException ex) when (
                (localToken.IsCancellationRequested && ex.CancellationToken == localToken) ||
                (cancellationToken.IsCancellationRequested && ex.CancellationToken == cancellationToken))
            {
                // If the task was canceled, ignore it
            }
        }
        finally
        {
            ReleaseRun(localCts);
        }
    }

    private bool TryBeginRun(
        CancellationToken cancellationToken,
        [System.Diagnostics.CodeAnalysis.NotNullWhen(true)] out CancellationTokenSource? localCts,
        out CancellationToken localToken,
        out CancellationTokenSource? previousCts)
    {
        lock (_syncLock)
        {
            _isCompleted = false;

            if (_disposedValue)
            {
                localCts = null;
                localToken = default;
                previousCts = null;
                return false;
            }

            localCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            localToken = localCts.Token;
            previousCts = _cancellationTokenSource;
            _cancellationTokenSource = localCts;
            return true;
        }
    }

    private static async Task CancelPreviousAsync(CancellationTokenSource? previousCts)
    {
        if (previousCts is null)
        {
            return;
        }

        try
        {
            await previousCts.CancelAsync();
        }
        catch (ObjectDisposedException)
        {
            // The previous run already completed and disposed its CTS.
        }
    }

    private void MarkCompletedIfCurrent(CancellationTokenSource localCts, CancellationToken localToken)
    {
        lock (_syncLock)
        {
            if (!localToken.IsCancellationRequested && ReferenceEquals(_cancellationTokenSource, localCts))
            {
                _isCompleted = true;
            }
        }
    }

    private void ReleaseRun(CancellationTokenSource localCts)
    {
        lock (_syncLock)
        {
            if (ReferenceEquals(_cancellationTokenSource, localCts))
            {
                _cancellationTokenSource = null;
            }
        }

        localCts.Dispose();
    }

    /// <summary>
    /// Cancel the current debounced task.
    /// </summary>
    public void Cancel()
    {
        try
        {
            _cancellationTokenSource?.Cancel();
        }
        catch (ObjectDisposedException)
        {
            // Already completed and disposed.
        }
    }

    /// <summary>
    /// Gets a value indicating whether the action has been completed.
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
}

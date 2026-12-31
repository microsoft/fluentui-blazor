// ------------------------------------------------------------------------
// This file is licensed to you under the MIT License.
// ------------------------------------------------------------------------

using System.Diagnostics;
using Microsoft.Extensions.Time.Testing;
using Microsoft.FluentUI.AspNetCore.Components.Utilities;
using Xunit;

namespace Microsoft.FluentUI.AspNetCore.Components.Tests.Utilities;

public class DebounceTests
{
    private readonly ITestOutputHelper Output;

    public DebounceTests(ITestOutputHelper output)
    {
        Output = output;
    }

    [Fact]
    public async Task Debounce_Default()
    {
        var timeProvider = new FakeTimeProvider();
        var debounce = new Debounce(timeProvider);

        // Arrange
        var actionCalled = false;

        Assert.False(debounce.IsCompleted);

        // Act
        var task = debounce.RunAsync(50, async () =>
        {
            actionCalled = true;
            await Task.CompletedTask;
        }, TestContext.Current.CancellationToken);

        timeProvider.Advance(TimeSpan.FromMilliseconds(49));

        Assert.False(actionCalled);

        timeProvider.Advance(TimeSpan.FromMilliseconds(1));
        await task;

        // Assert
        Assert.True(debounce.IsCompleted);
        Assert.True(actionCalled);
    }

    [Fact]
    public async Task Debounce_MultipleCalls()
    {
        var debounce = new Debounce();

        // Arrange
        var actionCalledCount = 0;
        var actionCalled = string.Empty;

        // Act 1
        var t1 = debounce.RunAsync(50, async () =>
        {
            actionCalled = "Step1";
            actionCalledCount++;
            await Task.CompletedTask;
        }, TestContext.Current.CancellationToken);

        Assert.False(debounce.IsCompleted);

        // Act 2
        var t2 = debounce.RunAsync(40, async () =>
        {
            actionCalled = "Step2";
            actionCalledCount++;
            await Task.CompletedTask;
        }, TestContext.Current.CancellationToken);

        await Task.WhenAll(t1, t2);

        // Assert
        Assert.True(debounce.IsCompleted);
        Assert.Equal("Step2", actionCalled);
        Assert.Equal(1, actionCalledCount);
    }

    /************************************/

    [Fact]
    public async Task Debounce_Disposed()
    {
        // Arrange
        var debounce = new Debounce();
        var actionCalled = false;

        // Act
        debounce.Dispose();

        await debounce.RunAsync(50, async () =>
        {
            actionCalled = true;
            await Task.CompletedTask;
        }, TestContext.Current.CancellationToken);

        // Assert
        Assert.False(actionCalled);
    }

    [Fact]
    public async Task Debounce_IsCompleted()
    {
        var debounce = new Debounce();

        // Act
        await debounce.RunAsync(50, async () =>
        {
            await Task.CompletedTask;
        }, TestContext.Current.CancellationToken);

        // Assert
        Assert.True(debounce.IsCompleted);
    }

    [Fact]
    public async Task Debounce_Cancel()
    {
        await Task.CompletedTask;

        var debounce = new Debounce();

        // Act
        _ = debounce.RunAsync(50, async () =>
        {
            await Task.CompletedTask;
        }, TestContext.Current.CancellationToken);

        debounce.Cancel();

        // Assert
        Assert.False(debounce.IsCompleted);
    }

    [Fact]
    public async Task Debounce_Exception()
    {
        var debounce = new Debounce();

        await Assert.ThrowsAsync<InvalidProgramException>(async () =>
        {
            // Act
            await debounce.RunAsync(50, async () =>
            {
                await Task.CompletedTask;
                throw new InvalidProgramException("Error");     // Simulate an exception
            }, TestContext.Current.CancellationToken);
        });

        // Assert
        Assert.False(debounce.IsCompleted);
    }

    [Fact]
    public async Task Debounce_DelayMustBePositive()
    {
        var debounce = new Debounce();

        // Act
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(async () =>
        {
            await debounce.RunAsync(-10, () => Task.CompletedTask, TestContext.Current.CancellationToken);
        });
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Debounce_FirstRunAlreadyStarted(bool checkCancellationRequested)
    {
        var debounce = new Debounce();
        var watcher = Stopwatch.StartNew();

        // Arrange
        var step1Started = false;
        var actionCalledCount = 0;

        // Act
        var t1 = debounce.RunAsync(10, async ct =>
        {
            step1Started = true;
            Output.WriteLine($"{watcher.ElapsedMilliseconds}ms: Step1 Started");

            // Simulate some work
            await Task.Delay(50, Xunit.TestContext.Current.CancellationToken);

            // Check if cancellation was requested
            if (checkCancellationRequested && ct.IsCancellationRequested)
            {
                Output.WriteLine($"{watcher.ElapsedMilliseconds}ms: Step1 CANCELLED");
                return;
            }

            actionCalledCount++;

            Output.WriteLine($"{watcher.ElapsedMilliseconds}ms: Step1 Completed");
        }, TestContext.Current.CancellationToken);

        // Wait for Step1 to start.
        while (!step1Started)
        {
            await Task.Delay(5, Xunit.TestContext.Current.CancellationToken);
        }

        var t2 = debounce.RunAsync(10, async () =>
        {
            Output.WriteLine($"{watcher.ElapsedMilliseconds}ms: Step2 Started");

            await Task.CompletedTask;
            actionCalledCount++;

            Output.WriteLine($"{watcher.ElapsedMilliseconds}ms: Step2 Completed");
        }, TestContext.Current.CancellationToken);

        // Wait for both tasks to complete
        await Task.WhenAll(t1, t2);

        // Assert
        if (checkCancellationRequested)
        {
            Assert.Equal(1, actionCalledCount);
        }
        else
        {
            Assert.Equal(2, actionCalledCount);
        }
    }

    [Fact]
    public async Task Debounce_ThrowIfCancellationRequested_IgnoresOperationCanceledException()
    {
        var debounce = new Debounce();
        var step1Started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var allowStep1Continue = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        var t1 = debounce.RunAsync(1, async ct =>
        {
            step1Started.SetResult();
            await allowStep1Continue.Task;
            ct.ThrowIfCancellationRequested();
        }, TestContext.Current.CancellationToken);

        await step1Started.Task;
        debounce.Cancel();
        allowStep1Continue.SetResult();

        await t1;

        Assert.False(debounce.IsCompleted);
    }

    [Fact]
    public async Task Debounce_SupersededRun_DoesNotMarkIsCompletedWhileNewerRunIsPending()
    {
        var timeProvider = new FakeTimeProvider();
        var debounce = new Debounce(timeProvider);
        var step1Started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var allowStep1Finish = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        var t1 = debounce.RunAsync(10, async _ =>
        {
            step1Started.SetResult();
            await allowStep1Finish.Task;
        }, TestContext.Current.CancellationToken);

        timeProvider.Advance(TimeSpan.FromMilliseconds(10));
        await step1Started.Task;

        var t2 = debounce.RunAsync(50, () => Task.CompletedTask, TestContext.Current.CancellationToken);

        allowStep1Finish.SetResult();
        await t1;

        Assert.False(debounce.IsCompleted);

        timeProvider.Advance(TimeSpan.FromMilliseconds(50));
        await t2;

        Assert.True(debounce.IsCompleted);
    }

    [Fact]
    public async Task Debounce_Dispose_CancelsRunningTask()
    {
        var timeProvider = new FakeTimeProvider();
        var debounce = new Debounce(timeProvider);
        var actionCalled = false;

        var task = debounce.RunAsync(50, () =>
        {
            actionCalled = true;
            return Task.CompletedTask;
        }, TestContext.Current.CancellationToken);

        debounce.Dispose();
        timeProvider.Advance(TimeSpan.FromMilliseconds(50));
        await task;

        Assert.False(actionCalled);
        Assert.False(debounce.IsCompleted);
    }

    [Fact]
    public async Task Debounce_UnrelatedOperationCanceledException_IsNotSuppressed()
    {
        var debounce = new Debounce();
        using var unrelatedCts = new CancellationTokenSource();
        unrelatedCts.Cancel();

        await Assert.ThrowsAsync<OperationCanceledException>(async () =>
        {
            await debounce.RunAsync(1, _ =>
            {
                unrelatedCts.Token.ThrowIfCancellationRequested();
                return Task.CompletedTask;
            }, TestContext.Current.CancellationToken);
        });

        Assert.False(debounce.IsCompleted);
    }

    [Fact]
    public async Task Debounce_ParentCancellationToken_InFuncTaskOverload_SuppressesCancellation()
    {
        var debounce = new Debounce();
        using var parentCts = new CancellationTokenSource();
        var actionStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var allowActionContinue = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        var task = debounce.RunAsync(1, async () =>
        {
            actionStarted.SetResult();
            await allowActionContinue.Task;
            parentCts.Token.ThrowIfCancellationRequested();
        }, parentCts.Token);

        await actionStarted.Task;
        parentCts.Cancel();
        allowActionContinue.SetResult();

        await task;

        Assert.False(debounce.IsCompleted);
    }

    [Fact]
    public async Task Debounce_CompletedRun_DetachesFromParentToken()
    {
        var debounce = new Debounce();
        using var parentCts = new CancellationTokenSource();
        CancellationToken capturedToken = default;

        await debounce.RunAsync(1, ct =>
        {
            capturedToken = ct;
            return Task.CompletedTask;
        }, parentCts.Token);

        parentCts.Cancel();

        Assert.False(capturedToken.IsCancellationRequested);
    }

    [Fact]
    public async Task Debounce_UncanceledLocalToken_OperationCanceledException_IsNotSuppressed()
    {
        var debounce = new Debounce();

        await Assert.ThrowsAsync<OperationCanceledException>(async () =>
        {
            await debounce.RunAsync(1, ct => throw new OperationCanceledException(ct), TestContext.Current.CancellationToken);
        });

        Assert.False(debounce.IsCompleted);
    }

    [Fact]
    public async Task Debounce_SupersededRun_ExecutesCancellationCallbacksOnceBeforeDisposing()
    {
        var timeProvider = new FakeTimeProvider();
        var debounce = new Debounce(timeProvider);
        var step1Started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var allowStep1Finish = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var callbackCount = 0;

        var t1 = debounce.RunAsync(10, async ct =>
        {
            ct.Register(() => Interlocked.Increment(ref callbackCount));
            step1Started.SetResult();
            await allowStep1Finish.Task;
        }, TestContext.Current.CancellationToken);

        timeProvider.Advance(TimeSpan.FromMilliseconds(10));
        await step1Started.Task;

        var t2 = debounce.RunAsync(50, () => Task.CompletedTask, TestContext.Current.CancellationToken);

        allowStep1Finish.SetResult();
        await t1;

        Assert.Equal(1, Volatile.Read(ref callbackCount));
        Assert.False(debounce.IsCompleted);

        timeProvider.Advance(TimeSpan.FromMilliseconds(50));
        await t2;

        Assert.True(debounce.IsCompleted);
        Assert.Equal(1, Volatile.Read(ref callbackCount));
    }

    [Fact]
    public async Task Debounce_Cancel_WithBlockedCallback_DoesNotDisposeSourcePrematurely()
    {
        var timeProvider = new FakeTimeProvider();
        var debounce = new Debounce(timeProvider);
        var actionStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var callbackStarted = new ManualResetEventSlim(false);
        var allowCallbackFinish = new ManualResetEventSlim(false);
        var allowActionFinish = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        WaitHandle? accessedWaitHandle = null;

        var runTask = debounce.RunAsync(10, async ct =>
        {
            ct.Register(() =>
            {
                callbackStarted.Set();
                allowCallbackFinish.Wait();
                accessedWaitHandle = ct.WaitHandle;
            });

            actionStarted.SetResult();
            await allowActionFinish.Task;
        }, TestContext.Current.CancellationToken);

        timeProvider.Advance(TimeSpan.FromMilliseconds(10));
        await actionStarted.Task;

        var cancelTask = Task.Run(debounce.Cancel, TestContext.Current.CancellationToken);
        callbackStarted.Wait(TestContext.Current.CancellationToken);

        // Let the action finish while Cancel() is still blocked inside the callback.
        allowActionFinish.SetResult();
        await Task.Delay(20, TestContext.Current.CancellationToken);
        Assert.False(runTask.IsCompleted);

        allowCallbackFinish.Set();
        await Task.WhenAll(cancelTask, runTask);

        Assert.NotNull(accessedWaitHandle);
        Assert.False(debounce.IsCompleted);
    }

    [Fact]
    public async Task Debounce_SupersededRunAfterCancel_PreservesInFlightCancellationTask()
    {
        var timeProvider = new FakeTimeProvider();
        var debounce = new Debounce(timeProvider);
        var actionStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var callbackStarted = new ManualResetEventSlim(false);
        var allowCallbackFinish = new ManualResetEventSlim(false);
        var allowActionFinish = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        WaitHandle? accessedWaitHandle = null;

        var t1 = debounce.RunAsync(10, async ct =>
        {
            ct.Register(() =>
            {
                callbackStarted.Set();
                allowCallbackFinish.Wait();
                accessedWaitHandle = ct.WaitHandle;
            });

            actionStarted.SetResult();
            await allowActionFinish.Task;
        }, TestContext.Current.CancellationToken);

        timeProvider.Advance(TimeSpan.FromMilliseconds(10));
        await actionStarted.Task;

        var cancelTask = Task.Run(debounce.Cancel, TestContext.Current.CancellationToken);
        callbackStarted.Wait(TestContext.Current.CancellationToken);

        // Supersede t1 while Cancel() is still blocked in t1's callback.
        var t2 = debounce.RunAsync(50, () => Task.CompletedTask, TestContext.Current.CancellationToken);

        allowActionFinish.SetResult();
        await Task.Delay(20, TestContext.Current.CancellationToken);
        Assert.False(t1.IsCompleted);

        allowCallbackFinish.Set();
        await Task.WhenAll(cancelTask, t1);

        Assert.NotNull(accessedWaitHandle);

        timeProvider.Advance(TimeSpan.FromMilliseconds(50));
        await t2;

        Assert.True(debounce.IsCompleted);
    }

    [Fact]
    public async Task Debounce_ConcurrentCancelCalls_DoNotCompleteCancellationEarly()
    {
        var timeProvider = new FakeTimeProvider();
        var debounce = new Debounce(timeProvider);
        var actionStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var callbackStarted = new ManualResetEventSlim(false);
        var allowCallbackFinish = new ManualResetEventSlim(false);
        var allowActionFinish = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        WaitHandle? accessedWaitHandle = null;

        var runTask = debounce.RunAsync(10, async ct =>
        {
            ct.Register(() =>
            {
                callbackStarted.Set();
                allowCallbackFinish.Wait();
                accessedWaitHandle = ct.WaitHandle;
            });

            actionStarted.SetResult();
            await allowActionFinish.Task;
        }, TestContext.Current.CancellationToken);

        timeProvider.Advance(TimeSpan.FromMilliseconds(10));
        await actionStarted.Task;

        var cancelTask1 = Task.Run(debounce.Cancel, TestContext.Current.CancellationToken);
        callbackStarted.Wait(TestContext.Current.CancellationToken);

        // Second concurrent Cancel() must not complete cancellation early while cancelTask1 is in its callback.
        var cancelTask2 = Task.Run(debounce.Cancel, TestContext.Current.CancellationToken);
        await cancelTask2;

        allowActionFinish.SetResult();
        await Task.Delay(20, TestContext.Current.CancellationToken);
        Assert.False(runTask.IsCompleted);

        allowCallbackFinish.Set();
        await Task.WhenAll(cancelTask1, runTask);

        Assert.NotNull(accessedWaitHandle);
        Assert.False(debounce.IsCompleted);
    }
}

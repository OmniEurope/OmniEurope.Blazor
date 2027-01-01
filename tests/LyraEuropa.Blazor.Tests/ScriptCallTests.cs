using System.Collections.Concurrent;
using System.Diagnostics;
using LyraEuropa.Blazor.Components;
using Microsoft.JSInterop;

namespace LyraEuropa.Blazor.Tests;

/// <summary>
/// The one helper that turns the end of the page under a script call into an outcome: a lost circuit, a disposal in flight
/// and the page ending during a release are reported, every other failure propagates unchanged.
/// </summary>
public sealed class ScriptCallTests
{
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(20);

    [Fact]
    public async Task Run_CompletedCall_ReportsCompleted()
    {
        var ran = false;

        var outcome = await ScriptCall.RunAsync(() => { ran = true; return Task.CompletedTask; });

        Assert.True(ran);
        Assert.Equal(ScriptCallOutcome.Completed, outcome);
    }

    [Fact]
    public async Task Run_LostCircuit_ReportsPageGone()
    {
        var outcome = await ScriptCall.RunAsync(() => Task.FromException(new JSDisconnectedException("gone")));

        Assert.Equal(ScriptCallOutcome.PageGone, outcome);
    }

    [Fact]
    public async Task Run_ScriptFailure_Propagates()
    {
        await Assert.ThrowsAsync<JSException>(() => ScriptCall.RunAsync(() => Task.FromException(new JSException("refused"))));
    }

    [Fact]
    public async Task RunWhileAlive_CompletedCall_ReportsCompleted()
    {
        var outcome = await ScriptCall.RunAsync(() => Task.CompletedTask, () => false);

        Assert.Equal(ScriptCallOutcome.Completed, outcome);
    }

    [Fact]
    public async Task RunWhileAlive_LostCircuit_ReportsPageGone()
    {
        var outcome = await ScriptCall.RunAsync(() => Task.FromException(new JSDisconnectedException("gone")), () => false);

        Assert.Equal(ScriptCallOutcome.PageGone, outcome);
    }

    [Fact]
    public async Task RunWhileAlive_ModuleReleasedByTheDisposal_ReportsDisposed()
    {
        var outcome = await ScriptCall.RunAsync(() => Task.FromException(new ObjectDisposedException("module")), () => true);

        Assert.Equal(ScriptCallOutcome.Disposed, outcome);
    }

    [Fact]
    public async Task RunWhileAlive_ObjectDisposedWhileTheComponentLives_Propagates()
    {
        await Assert.ThrowsAsync<ObjectDisposedException>(
            () => ScriptCall.RunAsync(() => Task.FromException(new ObjectDisposedException("module")), () => false));
    }

    [Fact]
    public async Task RunWithResult_CompletedCall_KeepsTheResult()
    {
        var (outcome, value) = await ScriptCall.RunAsync(() => Task.FromResult(42), -1);

        Assert.Equal(ScriptCallOutcome.Completed, outcome);
        Assert.Equal(42, value);
    }

    [Fact]
    public async Task RunWithResult_LostCircuit_GivesTheFallback()
    {
        var (outcome, value) = await ScriptCall.RunAsync(() => Task.FromException<int>(new JSDisconnectedException("gone")), -1);

        Assert.Equal(ScriptCallOutcome.PageGone, outcome);
        Assert.Equal(-1, value);
    }

    [Fact]
    public async Task Release_CompletedRelease_ReportsCompleted()
    {
        var outcome = await ScriptCall.ReleaseAsync(() => Task.CompletedTask);

        Assert.Equal(ScriptCallOutcome.Completed, outcome);
    }

    [Theory]
    [InlineData("circuit")]
    [InlineData("runtime")]
    [InlineData("unload")]
    public async Task Release_PageEnding_ReportsPageGone(string cause)
    {
        Exception exception = cause switch
        {
            "circuit" => new JSDisconnectedException("gone"),
            "runtime" => new ObjectDisposedException("runtime"),
            _ => new TaskCanceledException("unloaded"),
        };

        var outcome = await ScriptCall.ReleaseAsync(() => Task.FromException(exception));

        Assert.Equal(ScriptCallOutcome.PageGone, outcome);
    }

    [Fact]
    public async Task Release_ScriptFailure_Propagates()
    {
        await Assert.ThrowsAsync<JSException>(() => ScriptCall.ReleaseAsync(() => Task.FromException(new JSException("refused"))));
    }

    [Fact]
    public async Task Release_ThePageNeverAnswers_ReportsUnanswered_AndGoesOnWhenThePageAnswersLate()
    {
        var answer = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var released = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        var outcome = await ScriptCall.ReleaseAsync(async () =>
        {
            await answer.Task;
            released.SetResult();
        }).WaitAsync(Patience, Xunit.TestContext.Current.CancellationToken);

        Assert.Equal(ScriptCallOutcome.Unanswered, outcome);
        Assert.False(released.Task.IsCompleted);
        answer.SetResult();
        await released.Task.WaitAsync(Patience, Xunit.TestContext.Current.CancellationToken);
    }

    [Fact]
    public async Task WithinLimit_AStepThatEndsInTime_IsAwaited_AndItsFailurePropagates()
    {
        var step = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var waiting = ScriptCall.WithinLimitAsync(() => step.Task);
        Assert.False(waiting.IsCompleted);
        step.SetResult();
        Assert.True(await waiting);

        await Assert.ThrowsAsync<InvalidOperationException>(() => ScriptCall.WithinLimitAsync(() => Task.FromException(new InvalidOperationException("refused"))));
    }

    [Fact]
    public async Task WithinLimit_AStepThatFailsAfterTheLimit_IsTraced_ButNotThePageEnding()
    {
        var mark = Guid.NewGuid().ToString("N");
        using var listener = new MarkedTraces(mark);
        Trace.Listeners.Add(listener);
        try
        {
            var gone = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var refused = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var answered = await Task.WhenAll(
                    ScriptCall.WithinLimitAsync(() => gone.Task),
                    ScriptCall.WithinLimitAsync(() => refused.Task))
                .WaitAsync(Patience, Xunit.TestContext.Current.CancellationToken);
            Assert.Equal([false, false], answered);

            gone.SetException(new JSDisconnectedException($"gone {mark}"));
            refused.SetException(new JSException($"refused {mark}"));
            await listener.First.WaitAsync(Patience, Xunit.TestContext.Current.CancellationToken);

            var entry = Assert.Single(listener.Entries);
            Assert.Equal(TraceEventType.Warning, entry.Type);
            Assert.Contains($"refused {mark}", entry.Message, StringComparison.Ordinal);
        }
        finally
        {
            Trace.Listeners.Remove(listener);
        }
    }

    /// <summary>The traced events that name <c>mark</c>: the listeners are those of the whole test process.</summary>
    private sealed class MarkedTraces(string mark) : TraceListener
    {
        private readonly TaskCompletionSource _first = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public ConcurrentQueue<(TraceEventType Type, string Message)> Entries { get; } = new();

        public Task First => _first.Task;

        public override void TraceEvent(TraceEventCache? eventCache, string source, TraceEventType eventType, int id, string? format, params object?[]? args) =>
            Keep(eventType, args is null ? format : string.Format(System.Globalization.CultureInfo.InvariantCulture, format!, args));

        public override void TraceEvent(TraceEventCache? eventCache, string source, TraceEventType eventType, int id, string? message) =>
            Keep(eventType, message);

        public override void Write(string? message)
        {
        }

        public override void WriteLine(string? message)
        {
        }

        private void Keep(TraceEventType type, string? message)
        {
            if (message?.Contains(mark, StringComparison.Ordinal) == true)
            {
                Entries.Enqueue((type, message));
                _first.TrySetResult();
            }
        }
    }
}

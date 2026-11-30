using OmniEurope.Blazor.Components;

namespace OmniEurope.Blazor.Tests;

/// <summary>
/// Waiting for the end of a preference opening: its own failure is not raised again (the calls that awaited it
/// got it), the caller's cancellation is.
/// </summary>
public sealed class PreferenceSessionTests
{
    [Fact]
    public async Task Ended_WithoutOpening_ReturnsAtOnce()
    {
        await PreferenceSession.EndedAsync(null, CancellationToken.None);
    }

    [Fact]
    public async Task Ended_FailedOpening_RaisesNothing()
    {
        var opening = Task.FromException<PreferenceSession?>(new InvalidOperationException("opening failed"));

        await PreferenceSession.EndedAsync(opening, CancellationToken.None);

        Assert.True(opening.IsFaulted);
    }

    [Fact]
    public async Task Ended_CallerCancelsWhileTheOpeningRuns_RaisesTheCancellation()
    {
        var opening = new TaskCompletionSource<PreferenceSession?>();
        using var cancellation = new CancellationTokenSource();

        var waiting = PreferenceSession.EndedAsync(opening.Task, cancellation.Token);
        await cancellation.CancelAsync();

        var raised = await Assert.ThrowsAnyAsync<OperationCanceledException>(() => waiting);
        Assert.Equal(cancellation.Token, raised.CancellationToken);
        Assert.False(opening.Task.IsCompleted);
    }

    [Fact]
    public async Task Ended_OpeningAlreadyEnded_ReturnsEvenWhenTheCallerCancelled()
    {
        using var cancellation = new CancellationTokenSource();
        await cancellation.CancelAsync();

        await PreferenceSession.EndedAsync(Task.FromResult<PreferenceSession?>(null), cancellation.Token);
    }
}

using OmniEurope.Blazor.Components;

namespace OmniEurope.Blazor.Tests;

/// <summary>
/// The helper that reports an operation stopped by its own token as an outcome: completed, stopped by the token,
/// or failed in any other way (a cancellation the token did not request included), which still propagates.
/// </summary>
public sealed class CancellableOperationTests
{
    [Fact]
    public async Task Run_CompletedOperation_ReportsTrue()
    {
        var ran = false;

        var completed = await CancellableOperation.RunAsync(_ =>
        {
            ran = true;
            return Task.CompletedTask;
        }, CancellationToken.None);

        Assert.True(completed);
        Assert.True(ran);
    }

    [Fact]
    public async Task Run_StoppedByItsToken_ReportsFalse()
    {
        using var cancellation = new CancellationTokenSource();

        var running = CancellableOperation.RunAsync(token => Task.Delay(Timeout.InfiniteTimeSpan, token), cancellation.Token);
        await cancellation.CancelAsync();

        Assert.False(await running);
    }

    [Fact]
    public async Task Run_CancellationTheTokenDidNotRequest_Propagates()
    {
        using var other = new CancellationTokenSource();
        await other.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            CancellableOperation.RunAsync(_ => Task.FromCanceled(other.Token), CancellationToken.None));
    }

    [Fact]
    public async Task Run_FailureAfterTheTokenWasCancelled_StillPropagates()
    {
        using var cancellation = new CancellationTokenSource();
        await cancellation.CancelAsync();

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            CancellableOperation.RunAsync(_ => Task.FromException(new InvalidOperationException("failed")), cancellation.Token));
    }

    [Fact]
    public async Task RunWithResult_CompletedOperation_KeepsTheResult()
    {
        var (completed, value) = await CancellableOperation.RunAsync(_ => Task.FromResult(42), CancellationToken.None);

        Assert.True(completed);
        Assert.Equal(42, value);
    }

    [Fact]
    public async Task RunWithResult_StoppedByItsToken_ReportsNotCompletedAndTheDefault()
    {
        using var cancellation = new CancellationTokenSource();

        var running = CancellableOperation.RunAsync(async token =>
        {
            await Task.Delay(Timeout.InfiniteTimeSpan, token);
            return "never";
        }, cancellation.Token);
        await cancellation.CancelAsync();
        var (completed, value) = await running;

        Assert.False(completed);
        Assert.Null(value);
    }

    [Fact]
    public async Task RunWithResult_SynchronousCancellationThrow_IsReportedToo()
    {
        using var cancellation = new CancellationTokenSource();
        await cancellation.CancelAsync();

        var (completed, _) = await CancellableOperation.RunAsync<int>(token =>
        {
            token.ThrowIfCancellationRequested();
            return Task.FromResult(1);
        }, cancellation.Token);

        Assert.False(completed);
    }
}

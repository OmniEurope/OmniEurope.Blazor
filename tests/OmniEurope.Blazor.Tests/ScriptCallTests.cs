using Microsoft.JSInterop;
using OmniEurope.Blazor.Components;

namespace OmniEurope.Blazor.Tests;

/// <summary>
/// The one helper that turns the end of the page under a script call into an outcome: a lost circuit, a disposal in flight
/// and the page ending during a release are reported, every other failure propagates unchanged.
/// </summary>
public sealed class ScriptCallTests
{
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
}

using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using Bunit;
using LyraEuropa.Blazor.Components;
using Microsoft.AspNetCore.Components;

namespace LyraEuropa.Blazor.Tests;

/// <summary>
/// A load that ends, a timer or a render keeps the dispatcher busy on another thread while the test goes on. Here that
/// moment is held, so that an event raised during it always finds the dispatcher busy.
/// </summary>
public sealed class SettledDispatchTests : LyraBunitContext
{
    [Fact]
    public async Task Click_ReturnsOnceTheHandlerRan_WhenTheDispatcherIsBusy()
    {
        var clicks = 0;
        var button = Render<LyraButton>(parameters => parameters
            .Add(component => component.OnClick, EventCallback.Factory.Create<Microsoft.AspNetCore.Components.Web.MouseEventArgs>(this, () => clicks++)));
        var element = button.Find("button");

        Assert.Equal(1, await WhileBusyAsync(() =>
        {
            element.Click();
            return clicks;
        }));
    }

    [Fact]
    public async Task InvokeAsync_ReturnsOnceTheWorkStarted_WhenTheDispatcherIsBusy()
    {
        var started = false;
        var button = Render<LyraButton>();

        Assert.True(await WhileBusyAsync(() =>
        {
            _ = button.InvokeAsync(() => { started = true; });
            return started;
        }));
    }

    [Fact]
    public async Task ClickAsync_StillReturnsBeforeTheEndOfWhatTheHandlerAwaits()
    {
        var gate = new TaskCompletionSource();
        var button = Render<LyraButton>(parameters => parameters
            .Add(component => component.OnClick, EventCallback.Factory.Create<Microsoft.AspNetCore.Components.Web.MouseEventArgs>(this, () => gate.Task)));

        var click = button.Find("button").ClickAsync();

        Assert.False(click.IsCompleted);
        gate.SetResult();
        await click;
    }

    [Fact]
    public async Task WaitForAssertion_ReturnsOnceTheWorkThatMetTheConditionIsOver()
    {
        using var waiting = new ManualResetEventSlim();
        var over = false;
        var button = Render<LyraButton>(parameters => parameters.Add(component => component.Class, "before"));
        var seen = RunOnAThreadOfItsOwn(() =>
        {
            button.WaitForAssertion(() => Assert.Contains("after", button.Markup, StringComparison.Ordinal));
            return over;
        }, waiting);
        waiting.Wait(Xunit.TestContext.Current.CancellationToken);

        // The work renders what the wait looks for, then goes on. A wait that returned at the render has all the time to
        // say so here; the right one is still waiting for this work, and the limit only ends that.
        await button.InvokeAsync(() =>
        {
            button.Render(parameters => parameters.Add(component => component.Class, "after"));
            SpinWait.SpinUntil(() => seen.IsCompleted, TimeSpan.FromMilliseconds(300));
            over = true;
        });

        Assert.True(await seen);
    }

    /// <summary>A new event used by a test needs its twin in <see cref="SettledDispatchExtensions"/>, or the race is back for it.</summary>
    [Fact]
    public void EveryEventTheTestsRaise_HasItsSettledTwin()
    {
        var assembly = typeof(SettledDispatchTests).Assembly;
        using var stream = File.OpenRead(assembly.Location);
        using var file = new PEReader(stream);
        var metadata = file.GetMetadataReader();
        string[] dispatchers = [nameof(EventHandlerDispatchExtensions), nameof(TriggerEventDispatchExtensions), nameof(RenderedComponentInvokeAsyncExtensions), nameof(RenderedComponentWaitForHelperExtensions)];
        var raised = metadata.MemberReferences
            .Select(metadata.GetMemberReference)
            .Where(member => member.Parent.Kind == HandleKind.TypeReference
                && dispatchers.Contains(metadata.GetString(metadata.GetTypeReference((TypeReferenceHandle)member.Parent).Name), StringComparer.Ordinal))
            .Select(member => metadata.GetString(member.Name))
            .ToHashSet(StringComparer.Ordinal);
        var settled = typeof(SettledDispatchExtensions).GetMethods(BindingFlags.Public | BindingFlags.Static)
            .Select(method => method.Name)
            .ToHashSet(StringComparer.Ordinal);

        Assert.Contains(nameof(SettledDispatchExtensions.Click), raised);
        Assert.Empty(raised.Except(settled, StringComparer.Ordinal));
    }

    /// <summary>
    /// Runs <paramref name="act"/> on its own thread while the dispatcher is held, until the thread has ended or waits for its turn.
    /// </summary>
    private async Task<TResult> WhileBusyAsync<TResult>(Func<TResult> act)
    {
        using var held = new ManualResetEventSlim();
        using var release = new ManualResetEventSlim();
        var turn = Task.Run(() => Renderer.Dispatcher.InvokeAsync(() =>
        {
            held.Set();
            release.Wait(Xunit.TestContext.Current.CancellationToken);
        }), Xunit.TestContext.Current.CancellationToken);
        held.Wait(Xunit.TestContext.Current.CancellationToken);

        var outcome = RunOnAThreadOfItsOwn(act, release);
        await turn;
        return await outcome;
    }

    /// <summary>Runs <paramref name="act"/>, and sets <paramref name="release"/> once its thread has ended or waits.</summary>
    private static Task<TResult> RunOnAThreadOfItsOwn<TResult>(Func<TResult> act, ManualResetEventSlim release)
    {
        var outcome = new TaskCompletionSource<TResult>(TaskCreationOptions.RunContinuationsAsynchronously);
        var caller = new Thread(() =>
        {
            try
            {
                outcome.SetResult(act());
            }
            catch (Exception exception)
            {
                outcome.SetException(exception);
            }
        });
        caller.Start();
        while (caller.IsAlive && (caller.ThreadState & ThreadState.WaitSleepJoin) == 0)
        {
            Thread.Yield();
        }

        release.Set();
        return outcome.Task;
    }
}

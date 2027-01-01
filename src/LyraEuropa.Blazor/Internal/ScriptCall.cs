using System.Diagnostics;

namespace LyraEuropa.Blazor.Components;

/// <summary>How a call to the page's script ended (see <see cref="ScriptCall"/>).</summary>
internal enum ScriptCallOutcome
{
    /// <summary>The call ran to its end.</summary>
    Completed,

    /// <summary>
    /// The page is gone under the call: the circuit of Blazor Server was lost (<see cref="JSDisconnectedException"/>), or, while
    /// releasing, the JavaScript runtime was disposed or the page unloaded. Nothing is left to do in that page.
    /// </summary>
    PageGone,

    /// <summary>The component was disposed while the call was in flight, and its script reference released under it.</summary>
    Disposed,

    /// <summary>
    /// The page did not answer a release within <see cref="ScriptCall.ReleaseLimit"/>: the disposal goes on without it, and the
    /// release still runs to its end should the page answer later.
    /// </summary>
    Unanswered,
}

/// <summary>
/// The one place where the end of the page under a script call becomes an outcome instead of an exception. A component
/// calls its script through these methods and branches on, or deliberately discards, the <see cref="ScriptCallOutcome"/>:
/// no call site catches <see cref="JSDisconnectedException"/> itself (a guard test refuses it), so the package holds no
/// empty catch for it. Every other failure propagates unchanged.
/// </summary>
internal static class ScriptCall
{
    /// <summary>
    /// How long a disposal waits for the page. A WebView host whose page was reloaded never answers the calls made to the
    /// former page, and attaches the new page only once every component of the former one is disposed: a disposal that
    /// waits without limit leaves the window blank.
    /// </summary>
    internal static readonly TimeSpan ReleaseLimit = TimeSpan.FromSeconds(2);

    /// <summary>Runs <paramref name="call"/>; a lost circuit is reported as <see cref="ScriptCallOutcome.PageGone"/>.</summary>
    /// <returns><see cref="ScriptCallOutcome.Completed"/> or <see cref="ScriptCallOutcome.PageGone"/>.</returns>
    internal static async Task<ScriptCallOutcome> RunAsync(Func<Task> call)
    {
        try
        {
            await call();
            return ScriptCallOutcome.Completed;
        }
        catch (JSDisconnectedException)
        {
            return ScriptCallOutcome.PageGone;
        }
    }

    /// <summary>
    /// Runs <paramref name="call"/> for a component that may be disposed meanwhile: a lost circuit is reported as
    /// <see cref="ScriptCallOutcome.PageGone"/>, and an <see cref="ObjectDisposedException"/> raised once
    /// <paramref name="isDisposed"/> is true (the module was released under the call) as <see cref="ScriptCallOutcome.Disposed"/>.
    /// The same exception while the component is alive is a real failure and propagates.
    /// </summary>
    /// <returns>How the call ended.</returns>
    internal static async Task<ScriptCallOutcome> RunAsync(Func<Task> call, Func<bool> isDisposed)
    {
        try
        {
            await call();
            return ScriptCallOutcome.Completed;
        }
        catch (JSDisconnectedException)
        {
            return ScriptCallOutcome.PageGone;
        }
        catch (ObjectDisposedException) when (isDisposed())
        {
            return ScriptCallOutcome.Disposed;
        }
    }

    /// <summary>Runs <paramref name="call"/> and keeps its result; a lost circuit is reported as <see cref="ScriptCallOutcome.PageGone"/>.</summary>
    /// <returns>The outcome, with the result when <see cref="ScriptCallOutcome.Completed"/> and <paramref name="fallback"/> otherwise.</returns>
    internal static async Task<(ScriptCallOutcome Outcome, T Value)> RunAsync<T>(Func<Task<T>> call, T fallback)
    {
        try
        {
            return (ScriptCallOutcome.Completed, await call());
        }
        catch (JSDisconnectedException)
        {
            return (ScriptCallOutcome.PageGone, fallback);
        }
    }

    /// <summary>
    /// Runs a release (a <c>detach</c>, a module disposal) during the owner's own disposal, when the page may be ending too: a
    /// lost circuit, a JavaScript runtime disposed before the owner (<see cref="ObjectDisposedException"/>) and a call cut by
    /// the page unloading (<see cref="TaskCanceledException"/>) are all <see cref="ScriptCallOutcome.PageGone"/>, since nothing
    /// is left to release in that page. A page that never answers does not hold the disposal: see <see cref="WithinLimitAsync"/>.
    /// </summary>
    /// <returns>
    /// <see cref="ScriptCallOutcome.Completed"/>, <see cref="ScriptCallOutcome.PageGone"/> or <see cref="ScriptCallOutcome.Unanswered"/>.
    /// </returns>
    internal static async Task<ScriptCallOutcome> ReleaseAsync(Func<Task> release)
    {
        var outcome = ScriptCallOutcome.Unanswered;
        return await WithinLimitAsync(async () => outcome = await ReleaseToEndAsync(release)) ? outcome : ScriptCallOutcome.Unanswered;
    }

    /// <summary>
    /// Runs <paramref name="disposal"/>, a step of a disposal that waits for the page (a script call, or a gate another script
    /// call holds), and stops waiting for it after <see cref="ReleaseLimit"/>. The step is not abandoned: it goes on by itself, so
    /// a page that was only slow still sees its listeners detached and its module released. Its failure within the limit
    /// propagates; a later one, which no caller waits for any more, is traced as a warning (<see cref="Trace"/>), the end of
    /// the page excepted.
    /// </summary>
    /// <returns>True when the step ended within the limit.</returns>
    internal static async Task<bool> WithinLimitAsync(Func<Task> disposal)
    {
        var running = disposal();
        if (!running.IsCompleted)
        {
            using var waiting = new CancellationTokenSource();
            if (await Task.WhenAny(running, Task.Delay(ReleaseLimit, waiting.Token)) != running)
            {
                TraceLateFailure(running);
                return false;
            }

            // The step ended first: the delay is released rather than left running.
            await waiting.CancelAsync();
        }

        await running;
        return true;
    }

    private static void TraceLateFailure(Task step) => _ = step.ContinueWith(
        static ended =>
        {
            // Reading the exception observes it; a page that ended meanwhile is no failure.
            var failure = ended.Exception!.GetBaseException();
            if (failure is not (JSDisconnectedException or ObjectDisposedException or OperationCanceledException))
            {
                Trace.TraceWarning("LyraEuropa.Blazor: a script step failed after the limit of a disposal that had gone on without it. {0}", failure);
            }
        },
        CancellationToken.None,
        TaskContinuationOptions.OnlyOnFaulted | TaskContinuationOptions.ExecuteSynchronously,
        TaskScheduler.Default);

    /// <summary>
    /// <see cref="ReleaseAsync"/> without its limit, for a step already run by <see cref="WithinLimitAsync"/>: what follows the
    /// release (the .NET references its listeners call) then waits for its real end.
    /// </summary>
    /// <returns><see cref="ScriptCallOutcome.Completed"/> or <see cref="ScriptCallOutcome.PageGone"/>.</returns>
    internal static async Task<ScriptCallOutcome> ReleaseToEndAsync(Func<Task> release)
    {
        try
        {
            await release();
            return ScriptCallOutcome.Completed;
        }
        catch (Exception exception) when (exception is JSDisconnectedException or ObjectDisposedException or TaskCanceledException)
        {
            return ScriptCallOutcome.PageGone;
        }
    }
}

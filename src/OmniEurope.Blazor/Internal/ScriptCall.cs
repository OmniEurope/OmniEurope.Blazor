namespace OmniEurope.Blazor.Components;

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
}

/// <summary>
/// The one place where the end of the page under a script call becomes an outcome instead of an exception. A component
/// calls its script through these methods and branches on, or deliberately discards, the <see cref="ScriptCallOutcome"/>:
/// no call site catches <see cref="JSDisconnectedException"/> itself (a guard test refuses it), so the package holds no
/// empty catch for it. Every other failure propagates unchanged.
/// </summary>
internal static class ScriptCall
{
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
    /// is left to release in that page.
    /// </summary>
    /// <returns><see cref="ScriptCallOutcome.Completed"/> or <see cref="ScriptCallOutcome.PageGone"/>.</returns>
    internal static async Task<ScriptCallOutcome> ReleaseAsync(Func<Task> release)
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

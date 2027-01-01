namespace LyraEuropa.Blazor.Components;

/// <summary>
/// The one place that imports a JavaScript module for a component (<c>import</c> through the JS runtime).
/// A guard test refuses any other <c>"import"</c> call in the package.
/// </summary>
/// <remarks>
/// What the loader adds to a plain import is a single new attempt after a <see cref="JSException"/> (a module
/// request that failed on the way, a transient network or script error). Everything else reaches the caller
/// unchanged, so each call site keeps the handling it always had: <see cref="JSDisconnectedException"/> (the
/// circuit is gone) and <see cref="OperationCanceledException"/> (the component's own disposal) are never
/// retried, and a second <see cref="JSException"/> is thrown as it came, for the caller to degrade or surface.
/// </remarks>
internal static class LyraScriptModule
{
    /// <summary>
    /// Imports the module at <paramref name="path"/>, once more after a <see cref="JSException"/>. The second
    /// failure and a lost circuit propagate untouched.
    /// </summary>
    internal static ValueTask<IJSObjectReference> ImportAsync(IJSRuntime javaScript, string path)
        => ImportAsync(javaScript, path, CancellationToken.None);

    /// <summary>
    /// Imports the module at <paramref name="path"/> under <paramref name="cancellationToken"/> (the owner's
    /// disposal), once more after a <see cref="JSException"/>. The second failure, a lost circuit and a
    /// cancellation propagate untouched, and a token cancelled meanwhile is never retried.
    /// </summary>
    internal static async ValueTask<IJSObjectReference> ImportAsync(
        IJSRuntime javaScript, string path, CancellationToken cancellationToken)
    {
        try
        {
            return await InvokeImportAsync(javaScript, path, cancellationToken);
        }
        catch (JSException) when (!cancellationToken.IsCancellationRequested)
        {
            return await InvokeImportAsync(javaScript, path, cancellationToken);
        }
    }

    private static ValueTask<IJSObjectReference> InvokeImportAsync(IJSRuntime javaScript, string path, CancellationToken cancellationToken)
        => cancellationToken.CanBeCanceled
            ? javaScript.InvokeAsync<IJSObjectReference>("import", cancellationToken, path)
            : javaScript.InvokeAsync<IJSObjectReference>("import", path);

    /// <summary>
    /// Imports the module at <paramref name="path"/> like <see cref="ImportAsync(IJSRuntime, string, CancellationToken)"/>.
    /// A component disposed meanwhile (<paramref name="isDisposed"/> is true on arrival) releases the module at
    /// once rather than keeping a reference nothing will dispose, and the result is null so the caller stops. A
    /// page ending while releasing it (see <see cref="ScriptCall.ReleaseAsync"/>) is ignored.
    /// </summary>
    internal static async Task<IJSObjectReference?> ImportAsync(IJSRuntime javaScript, string path, Func<bool> isDisposed)
    {
        var module = await ImportAsync(javaScript, path);
        if (!isDisposed())
        {
            return module;
        }

        // A page ending meanwhile already took the module with it: nothing is left to release.
        _ = await ScriptCall.ReleaseAsync(() => module.DisposeAsync().AsTask());

        return null;
    }

    /// <summary>
    /// A component's script step after a render: unless <paramref name="isDisposed"/>, waits for the module of
    /// <paramref name="moduleAsync"/> and, when it came and the component is still there, hands it to
    /// <paramref name="stepAsync"/>. A lost circuit ends the
    /// step: the component goes with it.
    /// </summary>
    internal static async Task AfterRenderAsync(
        Func<bool> isDisposed,
        Func<Task<IJSObjectReference?>> moduleAsync,
        Func<IJSObjectReference, Task> stepAsync)
    {
        if (isDisposed())
        {
            return;
        }

        // A lost circuit takes the component with it: the step ends there.
        _ = await ScriptCall.RunAsync(async () =>
        {
            // A component disposed while its module came (a module shared with an earlier render) steps no more:
            // its disposal already detached and released what it held.
            var module = await moduleAsync();
            if (module is not null && !isDisposed())
            {
                await stepAsync(module);
            }
        });
    }

    /// <summary>
    /// A component's disposal of its module: when <paramref name="moduleTask"/> was started and gave a module, calls
    /// its <c>detach</c> on <paramref name="element"/> then releases it. A page ending under the disposal (see
    /// <see cref="ScriptCall.ReleaseAsync"/>) is ignored, a page that never gives the module nor answers does not hold the
    /// disposal, and a detach that fails still lets the module go.
    /// </summary>
    internal static async Task DetachAndReleaseAsync(Task<IJSObjectReference?>? moduleTask, ElementReference element)
    {
        if (moduleTask is null)
        {
            return;
        }

        // A page ending under the disposal leaves nothing to release.
        _ = await ScriptCall.ReleaseAsync(async () =>
        {
            if (await moduleTask is not { } module)
            {
                return;
            }

            try
            {
                await module.InvokeVoidAsync("detach", element);
            }
            finally
            {
                await module.DisposeAsync();
            }
        });
    }
}

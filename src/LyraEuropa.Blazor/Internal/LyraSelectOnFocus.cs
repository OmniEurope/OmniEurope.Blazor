using Microsoft.AspNetCore.Components;

namespace LyraEuropa.Blazor.Components;

/// <summary>
/// What a text-entry field does for <c>SelectOnFocus</c>: follows its input element with the
/// <c>lyra-select-on-focus.js</c> module, which selects the whole content when the field is entered. Shared by
/// <c>LyraTextBox</c>, <c>LyraNumeric</c>, <c>LyraTextArea</c> and <c>LyraPassword</c>. The module is imported
/// the first time the parameter is on and never before; the owner calls <see cref="SyncAsync"/> after each
/// render and <see cref="DisposeAsync"/> when it is disposed.
/// </summary>
internal sealed class LyraSelectOnFocus(IJSRuntime javaScript) : IAsyncDisposable
{
    // Serialises the calls: on a Blazor Server circuit a later render can run while an earlier one still awaits the module.
    private readonly SemaphoreSlim _gate = new(1, 1);
    private IJSObjectReference? _module;
    private ElementReference? _attached;
    private bool _disposed;
    private bool _everEnabled;

    /// <summary>
    /// What a field's <c>OnAfterRenderAsync</c> does for <c>SelectOnFocus</c>: creates <paramref name="script"/> the first
    /// time the parameter is on, then follows <paramref name="field"/> with it; nothing happens while it has never been on.
    /// </summary>
    internal static Task FollowAsync(ref LyraSelectOnFocus? script, IJSRuntime javaScript, bool enabled, ElementReference field) =>
        enabled || script is not null
            ? (script ??= new LyraSelectOnFocus(javaScript)).SyncAsync(enabled, field)
            : Task.CompletedTask;

    /// <summary>
    /// What a field's <c>DisposeAsync</c> does: disposes <paramref name="input"/> (Blazor calls only <c>DisposeAsync</c> on a
    /// component that has both, so the input's own disposal goes through <c>Dispose</c>), then detaches
    /// <paramref name="script"/>, if any.
    /// </summary>
    internal static async ValueTask DisposeWithInputAsync(IDisposable input, LyraSelectOnFocus? script)
    {
        input.Dispose();
        if (script is not null)
        {
            await script.DisposeAsync();
        }
    }

    /// <summary>
    /// Attaches the script to <paramref name="field"/> when <paramref name="enabled"/>, follows it when the element is
    /// drawn anew, and detaches it when the parameter is turned off. Nothing is imported while it has never been on.
    /// A lost circuit is ignored.
    /// </summary>
    internal async Task SyncAsync(bool enabled, ElementReference field)
    {
        _everEnabled |= enabled;
        if (!_everEnabled)
        {
            return;
        }

        await _gate.WaitAsync();
        try
        {
            if (_disposed)
            {
                return;
            }

            // A lost circuit takes the field with it: the attachment ends there.
            _ = await ScriptCall.RunAsync(() => FollowFieldAsync(field, enabled));
        }
        finally
        {
            _gate.Release();
        }
    }

    private async Task FollowFieldAsync(ElementReference field, bool enabled)
    {
        if (enabled)
        {
            _module ??= await LyraScriptModule.ImportAsync(javaScript, LyraModules.SelectOnFocus);
            if (_attached?.Id == field.Id)
            {
                return;
            }

            await DetachAsync();
            await _module.InvokeVoidAsync("attach", field);
            _attached = field;
        }
        else
        {
            await DetachAsync();
        }
    }

    private async Task DetachAsync()
    {
        if (_attached is { } former && _module is not null)
        {
            _attached = null;
            await _module.InvokeVoidAsync("detach", former);
        }
    }

    /// <summary>
    /// Detaches the script and releases the module; a lost circuit is ignored, and a page that no longer answers (the gate
    /// may be held by a call made to it) does not hold the field's disposal.
    /// </summary>
    public async ValueTask DisposeAsync()
    {
        _disposed = true;
        _ = await ScriptCall.WithinLimitAsync(ReleaseScriptAsync);
    }

    private async Task ReleaseScriptAsync()
    {
        await _gate.WaitAsync();
        try
        {
            if (_module is null)
            {
                return;
            }

            // A page ending under the disposal (lost circuit, disposed runtime, unload) leaves nothing to detach; the module
            // is still released on its own, so a failed detach never keeps it.
            _ = await ScriptCall.ReleaseAsync(DetachAsync);
            var module = _module;
            _module = null;
            _ = await ScriptCall.ReleaseAsync(() => module.DisposeAsync().AsTask());
        }
        finally
        {
            _gate.Release();
        }
    }
}

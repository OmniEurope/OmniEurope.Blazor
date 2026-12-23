namespace LyraEuropa.Blazor.Components.Journal;

/// <summary>
/// What the page knows of its browser tab, told by <c>lyra-system-journal.js</c>: whether it is shown, and whether
/// the lines are at their top. The only .NET object that script can call.
/// </summary>
internal sealed class JournalBrowser(IJSRuntime javaScript, Func<Task> changed) : IAsyncDisposable
{
    private DotNetObjectReference<JournalBrowser>? _self;
    private IJSObjectReference? _module;
    private ElementReference _root;
    private bool _disposed;

    /// <summary>Whether the tab is shown; true until the browser says otherwise.</summary>
    internal bool Visible { get; private set; } = true;

    /// <summary>Whether the lines are at their top; true until the browser says otherwise.</summary>
    internal bool AtTop { get; private set; } = true;

    internal async Task AttachAsync(ElementReference root)
    {
        _root = root;
        _self = DotNetObjectReference.Create(this);
        // A lost circuit takes the page with it, and a page left meanwhile has nothing to attach.
        _ = await ScriptCall.RunAsync(async () =>
        {
            _module = await LyraScriptModule.ImportAsync(javaScript, LyraModules.SystemJournal, () => _disposed);
            if (_module is not null)
            {
                await _module.InvokeVoidAsync("attach", _root, _self);
            }
        });
    }

    /// <summary>
    /// Other lines took the place of those on screen, from their top. The browser is asked where they stand: it only
    /// tells a change, and would compare the first scroll with the lines that are gone.
    /// </summary>
    internal Task StartOverAsync()
    {
        AtTop = true;
        return CallAsync("look");
    }

    /// <summary>
    /// A dialog opened from the page is closed. It gives the focus back to what opened it, unless that went with its line:
    /// the focus then goes to the lines, not to the document, where no key leads anywhere.
    /// </summary>
    internal Task KeepFocusAsync() => CallAsync("keepFocus");

    [JSInvokable]
    public Task OnBrowserChangedAsync(bool visible, bool atTop)
    {
        Visible = visible;
        AtTop = atTop;
        return changed();
    }

    private async Task CallAsync(string function)
    {
        if (_module is { } module)
        {
            _ = await ScriptCall.RunAsync(() => module.InvokeVoidAsync(function, _root).AsTask());
        }
    }

    public async ValueTask DisposeAsync()
    {
        _disposed = true;
        if (_module is { } module)
        {
            _ = await ScriptCall.ReleaseAsync(async () =>
            {
                await module.InvokeVoidAsync("detach", _root);
                await module.DisposeAsync();
            });
        }

        _self?.Dispose();
    }
}

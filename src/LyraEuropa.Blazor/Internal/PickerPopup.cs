namespace LyraEuropa.Blazor.Components;

/// <summary>
/// The panel of a date, time or date and time picker: whether it is open, and its wiring to
/// <c>lyra-focus.js</c>. The script closes the panel on a press outside it or on Escape, keeps a single
/// picker panel open on the page, stops the arrow and page keys from scrolling the page while a grid
/// or a column has the focus, and gives the focus back to the toggle when the panel closes from the
/// keyboard. The pickers share this class so that the three behave the same way.
/// </summary>
internal sealed class PickerPopup(IJSRuntime javaScript, Func<bool, Task> dismissed)
{
    private const string FocusModulePath = LyraModules.Focus;

    private IJSObjectReference? _module;
    private DotNetObjectReference<PickerPopupBridge>? _bridge;
    private bool _attached;
    private bool _released;
    private bool _restoreOnClose;
    private string? _focusSelector;

    internal string Key { get; } = $"lyra-picker-{Guid.NewGuid():N}";

    internal bool IsOpen { get; private set; }

    /// <summary>Opens the panel; after the render, the focus goes to the element the selector names.</summary>
    internal void Open(string focusSelector)
    {
        IsOpen = true;
        _focusSelector = focusSelector;
    }

    /// <summary>
    /// A press on the toggle: closes an open panel, the focus left where it is. A closed one opens: <paramref name="prepare"/>
    /// readies what the panel is to show and names the element that takes the focus, as in <see cref="Open"/>.
    /// </summary>
    internal void Toggle(Func<string> prepare)
    {
        if (IsOpen)
        {
            Close(restoreFocus: false);
            return;
        }

        Open(prepare());
    }

    /// <summary>Closes the panel, the focus left where it is, when the picker is disabled or read-only.</summary>
    /// <param name="locked">Whether the picker is disabled or read-only.</param>
    internal void CloseWhenLocked(bool locked)
    {
        if (locked)
        {
            Close(restoreFocus: false);
        }
    }

    /// <summary>Closes the panel; <paramref name="restoreFocus"/> gives the focus back to the toggle.</summary>
    internal void Close(bool restoreFocus)
    {
        if (!IsOpen)
        {
            return;
        }

        IsOpen = false;
        _focusSelector = null;
        _restoreOnClose = restoreFocus;
    }

    /// <summary>
    /// Whether a key pressed on the toggle is an Escape the script cannot see yet: the panel is open, but the
    /// listener of <c>lyra-focus.js</c> is attached only after the render that opens it (and the module import
    /// on the first opening). The picker closes the panel itself then, so an Escape typed at once is not lost.
    /// Once attached, the script handles Escape and stops it at the picker root.
    /// </summary>
    internal bool IsEscapeBeforeAttach(KeyboardEventArgs args) => IsOpen && !_attached && args.Key == "Escape";

    /// <summary>
    /// Handles a key pressed on the toggle: an Escape typed before the script listens closes the panel here. The
    /// panel closes once the event has finished its way up: closed during it (WebAssembly renders at once), the
    /// root would stop holding Escape back, and the dialog around the picker would close with it.
    /// </summary>
    internal async Task HandleToggleKeyDownAsync(KeyboardEventArgs args)
    {
        if (IsEscapeBeforeAttach(args))
        {
            await Task.Yield();
            Close(restoreFocus: true);
        }
    }

    /// <summary>Moves the focus, after the next render, to the element the selector names in the panel.</summary>
    internal void FocusAfterRender(string selector) => _focusSelector = selector;

    internal async Task AfterRenderAsync(ElementReference root, ElementReference panel, ElementReference toggle)
    {
        if (_released)
        {
            return;
        }

        if (IsOpen && !_attached)
        {
            if (_module is null)
            {
                var module = await LyraScriptModule.ImportAsync(javaScript, FocusModulePath);
                if (_released)
                {
                    // The picker left the page during the import: nothing is attached, the module goes.
                    await ReleaseAsync(module, null, attached: false, Key);
                    return;
                }

                _module = module;
            }

            _bridge ??= DotNetObjectReference.Create(new PickerPopupBridge(dismissed));
            _attached = true;
            await _module.InvokeVoidAsync("attachPicker", root, panel, toggle, _bridge, Key);
        }
        else if (!IsOpen && _attached)
        {
            _attached = false;
            var restore = _restoreOnClose;
            _restoreOnClose = false;
            await _module!.InvokeVoidAsync("detachPicker", Key, restore);
            return;
        }

        if (IsOpen && _focusSelector is { } selector && _module is not null)
        {
            _focusSelector = null;
            await _module.InvokeVoidAsync("focusPickerItem", panel, selector);
        }
    }

    /// <summary>
    /// Releases the listeners of a panel still open when its picker leaves the page. Called from a
    /// synchronous <c>Dispose</c>, so it only starts the release and never throws.
    /// </summary>
    internal void Release()
    {
        var module = _module;
        var bridge = _bridge;
        var attached = _attached;
        _released = true;
        _module = null;
        _bridge = null;
        _attached = false;
        _ = ReleaseAsync(module, bridge, attached, Key);
    }

    private static async Task ReleaseAsync(IJSObjectReference? module, DotNetObjectReference<PickerPopupBridge>? bridge, bool attached, string key)
    {
        try
        {
            if (module is not null)
            {
                // The circuit lost, the runtime disposed before the picker or the page unloading: nothing is left to release.
                _ = await ScriptCall.ReleaseAsync(async () =>
                {
                    if (attached)
                    {
                        await module.InvokeVoidAsync("detachPicker", key, false);
                    }

                    await module.DisposeAsync();
                });
            }
        }
        finally
        {
            bridge?.Dispose();
        }
    }
}

/// <summary>
/// The only .NET object the picker script can call. Kept apart from the pickers so that the callable
/// surface is internal rather than public API.
/// </summary>
internal sealed class PickerPopupBridge(Func<bool, Task> dismissed)
{
    /// <summary>A press outside the picker (<c>false</c>) or Escape inside it (<c>true</c>).</summary>
    [JSInvokable]
    public Task OnDismissRequestedAsync(bool fromKeyboard) => dismissed(fromKeyboard);
}

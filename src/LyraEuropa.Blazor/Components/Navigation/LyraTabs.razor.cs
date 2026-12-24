namespace LyraEuropa.Blazor.Components;

/// <summary>
/// Tabs: a strip of <see cref="LyraTabsItem"/> tabs over the panel of the selected one. The strip
/// scrolls sideways when it does not fit, and brings the selected tab into view when it first renders
/// and when the selection changes, without moving the page or the focus. A tab added or removed leaves
/// the strip where the reader scrolled it, unless that change hides the selected tab that was in view.
/// The Left and Right arrows, Home and End move between the tabs that are not disabled, in the order
/// the items are written. The keyboard is handled in the
/// browser (lyra-focus.js) once the strip has rendered: the arrows follow the reading direction of the
/// strip, focus stays on the tab, and the tab reached is selected.
/// </summary>
public partial class LyraTabs
{
    private readonly List<string> _registeredKeys = [];
    private readonly string _generatedId = $"lyra-tabs-{Guid.NewGuid():N}";
    private ElementReference _root;
    private ElementReference _strip;
    private ElementReference _container;
    private string? _wheelScopeAttached;
    private IJSObjectReference? _module;
    private bool _disposed;
    private KeyboardInterop? _keyboardInterop;
    private DotNetObjectReference<KeyboardInterop>? _selfReference;
    private string? _selectedValue;

    /// <summary>
    /// The key of the selected tab (<see cref="LyraTabsItem.Key"/>). Null, the default, selects the
    /// first tab; left unbound, the tabs keep the reader's choice themselves.
    /// </summary>
    [Parameter]
    public string? Value { get; set; }

    /// <summary>Raised with the key of the tab the reader selects, for <c>@bind-Value</c>.</summary>
    [Parameter]
    public EventCallback<string?> ValueChanged { get; set; }

    /// <summary>Accessible name of the strip (<c>role="tablist"</c>). Null, the default, is the localized "Tabs".</summary>
    [Parameter]
    public string? Label { get; set; }

    /// <summary>The tabs, <see cref="LyraTabsItem"/> in the order they are shown.</summary>
    [Parameter]
    public RenderFragment? ChildContent { get; set; }

    /// <summary>Builds every panel immediately while keeping inactive panels hidden.</summary>
    [Parameter]
    public bool RenderAllPanels { get; set; }

    /// <summary>
    /// Makes the selected panel the vertical scroll container: the tab strip, and whatever sits above
    /// the tabs, stay in place while the panel content scrolls under them. The tabs take the full height
    /// of their parent, which must therefore be sized (a flex item with a zero minimum, or a fixed height).
    /// Off by default: the panel then grows with its content and the page scrolls.
    /// </summary>
    [Parameter]
    public bool ScrollablePanels { get; set; }

    /// <summary>
    /// With <see cref="ScrollablePanels"/>, a CSS selector naming an ancestor (the page's content
    /// area, margins included) over which a vertical wheel turn scrolls the selected panel, and not
    /// only over the panel itself. The panel keeps its own wheel, so does any area under the pointer
    /// that can still scroll that way, and a panel that cannot scroll further lets the event go (to a
    /// grid's own <see cref="LyraDataGrid{TItem}.WheelScrollScope"/>, for one). Unset by default.
    /// </summary>
    [Parameter]
    public string? WheelScrollScope { get; set; }

    private string EffectiveLabel => LocalizeOr(Label, "TabsLabel");

    private string? EffectiveValue => Value ?? _selectedValue ?? (_registeredKeys.Count > 0 ? _registeredKeys[0] : null);

    private LyraTabsContext TabContext => new() { Value = EffectiveValue, SelectAsync = SelectAsync, RegisterKey = RegisterKey, Phase = LyraTabsPhase.Tab, IdPrefix = _generatedId };

    private LyraTabsContext PanelContext => new() { Value = EffectiveValue, SelectAsync = SelectAsync, RegisterKey = RegisterKey, Phase = LyraTabsPhase.Panel, RenderAllPanels = RenderAllPanels, IdPrefix = _generatedId };

    private string RegisterKey(string key)
    {
        if (!_registeredKeys.Contains(key, StringComparer.Ordinal))
        {
            _registeredKeys.Add(key);
        }

        return key;
    }

    private async Task SelectAsync(string key)
    {
        _selectedValue = key;
        StateHasChanged();
        await ValueChanged.InvokeAsync(key);
    }

    /// <summary>
    /// On the first render, loads the script that handles the keyboard and the sideways scrolling of the
    /// strip, and renders again so an unbound component marks its first tab selected. On every render,
    /// attaches or detaches the wheel scope when <see cref="ScrollablePanels"/> or
    /// <see cref="WheelScrollScope"/> changed. A lost circuit is ignored.
    /// </summary>
    /// <param name="firstRender">True on the first render of the component.</param>
    /// <returns>A task that completes once the script calls are done.</returns>
    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        // A lost circuit takes the page with it: there is nothing left to do.
        _ = await ScriptCall.RunAsync(async () =>
        {
            if (firstRender)
            {
                // Removed while the script loaded: DisposeAsync had no module to release yet, so the loader
                // released it on arrival, and nothing is configured for a strip that has left the page.
                var module = await LyraScriptModule.ImportAsync(JavaScript, LyraModules.Focus, () => _disposed);
                if (module is null)
                {
                    return;
                }

                _module = module;
                _keyboardInterop = new KeyboardInterop(SelectAsync);
                _selfReference = DotNetObjectReference.Create(_keyboardInterop);
                await _module.InvokeVoidAsync("configureTabs", _root, _selfReference);
                await _module.InvokeVoidAsync("configureTabsOverflow", _strip);
                if (Value is null && _registeredKeys.Count > 0)
                {
                    StateHasChanged();
                }
            }

            var scope = ScrollablePanels && !string.IsNullOrWhiteSpace(WheelScrollScope) ? WheelScrollScope.Trim() : null;
            if (_module is not null && !string.Equals(scope, _wheelScopeAttached, StringComparison.Ordinal))
            {
                await _module.InvokeVoidAsync(scope is null ? "detachTabsWheelScope" : "attachTabsWheelScope", _container, scope);
                _wheelScopeAttached = scope;
            }
        });
    }

    /// <summary>
    /// Detaches the wheel scope, the overflow watcher and the keyboard handling, then releases the script
    /// module and the .NET reference. A lost circuit is ignored.
    /// </summary>
    /// <returns>A task that completes once the script resources are released.</returns>
    public async ValueTask DisposeAsync()
    {
        _disposed = true;
        if (_module is not null)
        {
            // A lost circuit takes the page with it: there is nothing left to do.
            _ = await ScriptCall.ReleaseAsync(async () =>
            {
                await _module.InvokeVoidAsync("detachTabsWheelScope", _container, null);
                await _module.InvokeVoidAsync("disposeTabsOverflow", _strip);
                await _module.InvokeVoidAsync("disposeTabs", _root);
                await _module.DisposeAsync();
            });
        }
        _selfReference?.Dispose();
    }

    private sealed class KeyboardInterop(Func<string, Task> selectAsync)
    {
        [JSInvokable("LyraTabs.SelectFromKeyboard")]
        public Task SelectFromKeyboardAsync(string key) => selectAsync(key);
    }

    /// <summary>
    /// The density of this component and of what it holds (control heights, paddings, gaps), over
    /// the one it inherits from its theme scope or section. Null, the default, inherits it.
    /// </summary>
    [Parameter]
    public LyraDensity? Density { get; set; }
}

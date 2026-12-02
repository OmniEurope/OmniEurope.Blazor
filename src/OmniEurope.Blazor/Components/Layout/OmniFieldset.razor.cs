namespace OmniEurope.Blazor.Components;

/// <summary>
/// A group of fields under a legend (<c>fieldset</c>); <see cref="Collapsible"/>, a native disclosure
/// that folds away.
/// </summary>
public partial class OmniFieldset
{
    private const string ModulePath = OmniModules.Focus;
    private readonly ToggleInterop _toggleInterop;
    private ElementReference _details;
    private IJSObjectReference? _module;
    private DotNetObjectReference<ToggleInterop>? _selfReference;
    private bool _observing;
    private bool _disposed;
    private bool _expanded;
    private bool? _expandedParameter;

    /// <summary>Creates the fieldset; Blazor calls it when the component is rendered.</summary>
    public OmniFieldset()
    {
        _toggleInterop = new ToggleInterop(HandleToggledAsync);
    }

    /// <summary>The title of the group.</summary>
    [Parameter, EditorRequired]
    public RenderFragment? Legend { get; set; }

    /// <summary>The fields of the group.</summary>
    [Parameter, EditorRequired]
    public RenderFragment? ChildContent { get; set; }

    /// <summary>Disables every control of the group (<c>fieldset disabled</c>).</summary>
    [Parameter]
    public bool Disabled { get; set; }

    /// <summary>
    /// Whether the group folds away. A section of rarely used settings is worth grouping without
    /// making every reader scroll past it.
    /// </summary>
    [Parameter]
    public bool Collapsible { get; set; }

    /// <summary>
    /// Whether a collapsible group is open; true, the default. The disclosure is the browser's own
    /// from then on: it opens and closes without a round trip. Without <see cref="ExpandedChanged"/>
    /// this parameter only sets the state the group renders with; with it, it can be bound both ways.
    /// </summary>
    [Parameter]
    public bool Expanded { get; set; } = true;

    /// <summary>
    /// Raised with the new open state when the reader opens or closes a <see cref="Collapsible"/>
    /// group. The native element's <c>toggle</c> event is heard by a listener the package script
    /// adds, no inline handler, and only while this callback has a delegate: without one the group
    /// renders and behaves exactly as before, with no script. A change the host makes through
    /// <see cref="Expanded"/> is not reported back.
    /// </summary>
    [Parameter]
    public EventCallback<bool> ExpandedChanged { get; set; }

    /// <summary>Tracks the open state the host sets.</summary>
    protected override void OnParametersSet()
    {
        base.OnParametersSet();

        // The state the disclosure is known to be in: the host's value whenever it changes it, the
        // reader's otherwise, so a toggle the host caused itself is not echoed back to it.
        if (_expandedParameter != Expanded)
        {
            _expandedParameter = Expanded;
            _expanded = Expanded;
        }
    }

    /// <summary>
    /// Starts observing the native toggles of the disclosure while the fieldset is <see cref="Collapsible"/>
    /// and <see cref="ExpandedChanged"/> has a handler, and stops once either no longer holds. A lost
    /// circuit is ignored.
    /// </summary>
    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        var wanted = Collapsible && ExpandedChanged.HasDelegate;
        if (wanted == _observing)
        {
            return;
        }

        // A lost circuit ends the call here: the page is gone, and its disclosure with it: nothing left to observe.
        _ = await ScriptCall.RunAsync(async () =>
        {
            if (wanted)
            {
                if (_module is null)
                {
                    // Removed while the script loaded: DisposeAsync had no module to release yet, so the
                    // loader released it on arrival, and no .NET reference is made for a fieldset that has
                    // left the page (nothing would release it).
                    var module = await OmniScriptModule.ImportAsync(JavaScript, ModulePath, () => _disposed);
                    if (module is null)
                    {
                        return;
                    }

                    _module = module;
                }

                _selfReference ??= DotNetObjectReference.Create(_toggleInterop);
                await _module.InvokeVoidAsync("observeFieldsetToggle", _details, _selfReference);
                _observing = true;
            }
            else if (_module is not null)
            {
                // Either the callback went away or the disclosure did; a removed element resolves to
                // null in the script, which then has nothing to release.
                await _module.InvokeVoidAsync("disposeFieldsetToggle", _details);
                _observing = false;
            }
        });
    }

    private async Task HandleToggledAsync(bool open)
    {
        if (open == _expanded)
        {
            return;
        }

        _expanded = open;
        await ExpandedChanged.InvokeAsync(open);
    }

    /// <summary>Stops observing the disclosure and releases the interop module and the .NET reference.</summary>
    public async ValueTask DisposeAsync()
    {
        _disposed = true;
        if (_module is not null)
        {
            // A lost circuit takes the page with it: there is nothing left to do.
            _ = await ScriptCall.ReleaseAsync(async () =>
            {
                if (_observing)
                {
                    await _module.InvokeVoidAsync("disposeFieldsetToggle", _details);
                }

                await _module.DisposeAsync();
            });
        }

        _selfReference?.Dispose();
        GC.SuppressFinalize(this);
    }

    private sealed class ToggleInterop(Func<bool, Task> toggled)
    {
        [JSInvokable("OmniFieldset.Toggled")]
        public Task ToggledAsync(bool open) => toggled(open);
    }
}

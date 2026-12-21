
namespace LyraEuropa.Blazor.Components;

/// <summary>
/// A flex container that lays its children out in one direction with a gap from the spacing scale; a
/// horizontal stack can also wrap, scroll or collapse when it runs out of room (<see cref="Overflow"/>).
/// </summary>
public partial class LyraStack
{
    private ElementReference _strip;
    private IJSObjectReference? _module;
    private bool _scrollConfigured;
    private bool _disposed;

    /// <summary>The items of the stack. Required.</summary>
    [Parameter, EditorRequired]
    public RenderFragment? ChildContent { get; set; }

    /// <summary>The direction of the stack; <see cref="LyraOrientation.Vertical"/> by default.</summary>
    [Parameter]
    public LyraOrientation Orientation { get; set; } = LyraOrientation.Vertical;

    /// <summary>The space between the items; <see cref="LyraSpacing.Medium"/> by default.</summary>
    [Parameter]
    public LyraSpacing Gap { get; set; } = LyraSpacing.Medium;

    /// <summary>How the items sit across the direction of the stack; <see cref="LyraAlignment.Stretch"/> by default.</summary>
    [Parameter]
    public LyraAlignment Align { get; set; } = LyraAlignment.Stretch;

    /// <summary>How the items are spread along the direction of the stack; <see cref="LyraJustification.Start"/> by default.</summary>
    [Parameter]
    public LyraJustification Justify { get; set; } = LyraJustification.Start;

    /// <summary>
    /// What a horizontal stack does when it runs out of room. Only meaningful horizontally: a
    /// vertical stack overflows down the page, which the page already handles.
    /// </summary>
    [Parameter]
    public LyraStackOverflow Overflow { get; set; } = LyraStackOverflow.None;

    /// <summary>
    /// Lets the items flow onto further lines (<c>flex-wrap: wrap</c>) instead of staying on one, the gap
    /// separating the lines as well as the items: a row of badges or actions that must never overflow
    /// its container. Off by default. Ignored when <see cref="Overflow"/> is set, which keeps the items
    /// on one line by definition.
    /// </summary>
    [Parameter]
    public bool Wrap { get; set; }

    private string?[] StackClasses =>
    [
        "lyra-stack",
        $"lyra-stack--{Orientation.ToString().ToLowerInvariant()}",
        $"lyra-stack--gap-{LyraSpacingTokens.Suffix(Gap)}",
        $"lyra-stack--align-{Align.ToString().ToLowerInvariant()}",
        $"lyra-stack--justify-{Justify.ToString().ToLowerInvariant()}",
        Wrap && Overflow == LyraStackOverflow.None ? "lyra-stack--wrap" : null,
        Overflow == LyraStackOverflow.None ? null : $"lyra-stack--overflow-{Overflow.ToString().ToLowerInvariant()}"
    ];

    /// <summary>The scrolling row inside the wrapper; the host's own class stays on the wrapper.</summary>
    private string ViewportClass => CssClassBuilder.Combine([.. StackClasses, "lyra-stack-scroll__viewport"]);

    /// <summary>
    /// The chevrons follow the scroll position, which only the browser knows, so the shared overflow
    /// script owns them, as it does a tab strip's. Configured once the wrapper exists, released when a
    /// change of mode takes it away. A lost circuit is ignored.
    /// </summary>
    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        var scrolling = Overflow == LyraStackOverflow.Scroll;
        if (scrolling == _scrollConfigured)
        {
            return;
        }

        // A lost circuit takes the page with it: there is nothing left to do.
        _ = await ScriptCall.RunAsync(async () =>
        {
            if (_module is null)
            {
                // Removed while the script loaded: DisposeAsync had no module to release yet, so the loader
                // released it on arrival, and no chevron is configured once the stack has left the page.
                var module = await LyraScriptModule.ImportAsync(JavaScript, LyraModules.Focus, () => _disposed);
                if (module is null)
                {
                    return;
                }

                _module = module;
            }

            await _module.InvokeVoidAsync(scrolling ? "configureScrollOverflow" : "disposeScrollOverflow", _strip);
            _scrollConfigured = scrolling;
        });
    }

    /// <summary>Releases the scroll chevrons, if they were configured, and the interop module.</summary>
    public async ValueTask DisposeAsync()
    {
        _disposed = true;
        if (_module is null)
        {
            return;
        }

        // A lost circuit takes the page with it: there is nothing left to do.
        _ = await ScriptCall.ReleaseAsync(async () =>
        {
            if (_scrollConfigured)
            {
                await _module.InvokeVoidAsync("disposeScrollOverflow", _strip);
            }

            await _module.DisposeAsync();
        });
    }
}

using Microsoft.JSInterop;

namespace OmniEurope.Blazor.Components;

/// <summary>
/// The main landmark (<c>main</c>) of an <see cref="OmniLayout"/>, beside the sidebar in the
/// <see cref="OmniBody"/>: the page content, optionally narrowed to a centred column and optionally the
/// scroll container of the page.
/// </summary>
/// <remarks>
/// A page veil (<see cref="OmniPageVeil"/>) declared in the content covers this main area and nothing
/// else: the area draws it over its own frame, so the header and the sidebar stay visible.
/// The outermost main area (one not nested in another <see cref="OmniMain"/>) follows the user's content
/// width, <see cref="OmniAppearanceState.FullWidth"/>: when the user asks for the whole width, it is
/// drawn as <see cref="OmniLayoutWidth.FullWidth"/> whatever <see cref="ContentWidth"/> says; otherwise
/// <see cref="ContentWidth"/> is the centred column the user gets. A main area left at its default
/// (<see cref="OmniLayoutWidth.FullWidth"/>) is therefore unchanged by the setting.
/// </remarks>
public partial class OmniMain
{
    private const string InteropModulePath = OmniModules.Interop;

    private ElementReference _main;
    private IJSObjectReference? _module;
    private bool _watching;
    private bool _disposed;
    private AppearanceFollower? _shared;
    private readonly List<IHostedPageVeil> _veils = [];

    [Inject]
    private IJSRuntime JavaScript { get; set; } = default!;

    /// <summary>The page content. Required.</summary>
    [Parameter, EditorRequired]
    public RenderFragment? ChildContent { get; set; }

    /// <summary>The main area this one is nested in, if any: only the outermost follows the user's content width.</summary>
    [CascadingParameter]
    private OmniMain? Outer { get; set; }

    /// <summary>
    /// Whether the landmark can receive focus from script (<c>tabindex="-1"</c>), so a skip link or a
    /// navigation can move focus to the content without adding it to the tab order. On by default.
    /// </summary>
    [Parameter]
    public bool FocusTarget { get; set; } = true;

    /// <summary>The id of the element that names the landmark (<c>aria-labelledby</c>), such as the page title; none by default.</summary>
    [Parameter]
    public string? AriaLabelledBy { get; set; }

    /// <summary>
    /// How wide the content runs inside the main area: the whole of it, or a centred column capped
    /// at 90rem (<see cref="OmniLayoutWidth.Wide"/>) or 72rem (<see cref="OmniLayoutWidth.Content"/>).
    /// Only the content narrows; the header and the sidebar keep their width. The two caps are read from
    /// <c>--omni-layout-wide-width</c> and <c>--omni-layout-content-width</c>, so a host can set its own.
    /// </summary>
    [Parameter]
    public OmniLayoutWidth ContentWidth { get; set; } = OmniLayoutWidth.FullWidth;

    /// <summary>
    /// Makes the main area the scroll container of the page, filling the height its
    /// <see cref="OmniBody"/> leaves free. It scrolls across the whole width of the area, so the
    /// scrollbar sits at the window's edge even when <see cref="ContentWidth"/> centres the content,
    /// and the content keeps a gutter of <c>--omni-main-gutter</c> (by default the medium spacing).
    /// The shell has to be bounded in height for anything to scroll here: an <see cref="OmniLayout"/>
    /// whose body holds a scrollable main becomes a column, and the host gives it its height, for
    /// example the viewport's.
    /// </summary>
    [Parameter]
    public bool Scrollable { get; set; }

    /// <summary>
    /// With <see cref="Scrollable"/>, hides the page scrollbar until the page moves: it shows while the
    /// user scrolls and fades out shortly after, like an overlay scrollbar. Off by default.
    /// </summary>
    [Parameter]
    public bool AutoHideScrollbar { get; set; }

    /// <summary>The outermost main area follows the user's content width, once the preference is read.</summary>
    protected override Task OnInitializedAsync()
    {
        _shared = AppearanceFollower.Start(SharedAppearance, Outer is not null, () => InvokeAsync(StateHasChanged));
        return _shared?.State.LoadAsync() ?? Task.CompletedTask;
    }

    /// <summary>
    /// Whenever <see cref="Scrollable"/> and <see cref="AutoHideScrollbar"/> become both on, loads the
    /// interop module (once) and starts watching the scrolling that shows the scrollbar; when either
    /// turns off, stops watching. A lost circuit is ignored.
    /// </summary>
    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        var wanted = Scrollable && AutoHideScrollbar;
        if (wanted == _watching || _disposed)
        {
            return;
        }

        _watching = wanted;
        // A lost circuit ends the call here: the page is gone; nothing left to watch.
        _ = await ScriptCall.RunAsync(async () =>
        {
            if (!wanted)
            {
                if (_module is not null)
                {
                    await _module.InvokeVoidAsync("unwatchScrolling", _main);
                }

                return;
            }

            // A main area disposed while the module loads releases it and watches nothing.
            _module ??= await OmniScriptModule.ImportAsync(JavaScript, InteropModulePath, () => _disposed);
            if (_module is not null && !_disposed)
            {
                await _module.InvokeVoidAsync("watchScrolling", _main, "omni-main--scrolling");
            }
        });
    }

    /// <summary>Stops watching the scrolling and releases the interop module, if it was loaded.</summary>
    public async ValueTask DisposeAsync()
    {
        _disposed = true;
        _shared?.Dispose();
        if (_module is null)
        {
            return;
        }

        // A lost circuit takes the page with it: there is nothing left to do.
        _ = await ScriptCall.ReleaseAsync(async () =>
        {
            await _module.InvokeVoidAsync("unwatchScrolling", _main);
            await _module.DisposeAsync();
        });
    }

    /// <summary>Holds a page veil declared in this main area, which draws it over the area instead of in place.</summary>
    internal void AddVeil(IHostedPageVeil veil)
    {
        _veils.Add(veil);
        _ = InvokeAsync(StateHasChanged);
    }

    /// <summary>Lets go of a page veil that was disposed or moved to another scope.</summary>
    internal void RemoveVeil(IHostedPageVeil veil)
    {
        if (_veils.Remove(veil) && !_disposed)
        {
            _ = InvokeAsync(StateHasChanged);
        }
    }

    /// <summary>The width drawn: the whole width when the user asks for it, <see cref="ContentWidth"/> otherwise.</summary>
    private OmniLayoutWidth EffectiveWidth => _shared?.State.FullWidth == true ? OmniLayoutWidth.FullWidth : ContentWidth;

    private string? WidthClass => EffectiveWidth == OmniLayoutWidth.FullWidth
        ? null
        : $"omni-main--{EffectiveWidth.ToString().ToLowerInvariant()}";
}

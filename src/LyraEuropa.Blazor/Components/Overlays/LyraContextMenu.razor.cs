namespace LyraEuropa.Blazor.Components;

/// <summary>
/// A menu of <see cref="LyraMenuItem"/> opened on a region, the <see cref="TriggerContent"/>: a
/// right-click opens it at the pointer (a second one moves it), the ContextMenu key or Shift+F10
/// opens it under the region. In the menu the arrows, Home and End move through the items, Escape
/// closes and gives the focus back, Tab and a press outside close. The menu is drawn in the overlay
/// portal of <see cref="LyraComponentsHost"/> and kept inside the window.
/// </summary>
public partial class LyraContextMenu
{
    private readonly string _generatedId = $"lyra-context-menu-{Guid.NewGuid():N}";
    private RenderFragment? _popupFragment;
    private ElementReference _trigger;
    private LyraMenuController? _menu;

    [CascadingParameter]
    private LyraOverlayCoordinator? Coordinator { get; set; }

    /// <summary>
    /// Whether the menu is open, for a host that controls it (<c>@bind-Open</c>). Null, the default,
    /// leaves the menu its own state.
    /// </summary>
    [Parameter]
    public bool? Open { get; set; }

    /// <summary>Raised with the new state when the menu opens or closes, whether the host controls it or not.</summary>
    [Parameter]
    public EventCallback<bool> OpenChanged { get; set; }

    /// <summary>Accessible name of the open menu. Null, the default, is the localized "Context menu".</summary>
    [Parameter]
    public string? MenuLabel { get; set; }

    /// <summary>The region the menu belongs to: a right-click or the context-menu keys on it open the menu.</summary>
    [Parameter, EditorRequired]
    public RenderFragment? TriggerContent { get; set; }

    /// <summary>The items, <see cref="LyraMenuItem"/> in the order they are listed.</summary>
    [Parameter]
    public RenderFragment? ChildContent { get; set; }

    /// <summary>Leaves the region without its menu: the browser's own context menu shows instead.</summary>
    [Parameter]
    public bool Disabled { get; set; }

    /// <summary>
    /// The density of this component and of what it holds (control heights, paddings, gaps), over
    /// the one it inherits from its theme scope or section. Null, the default, inherits it.
    /// </summary>
    [Parameter]
    public LyraDensity? Density { get; set; }

    private LyraMenuController Menu => _menu ??= new LyraMenuController(
        JavaScript,
        new LyraMenuPortalBinding(this, LyraPortalKind.ContextMenu, () => Coordinator, () => Popup, () => Open, () => OpenChanged, StateHasChanged, InvokeAsync));

    private bool IsOpen => Menu.IsOpen();

    /// <summary>
    /// The menu is found by this id rather than by an element reference: rendered by the portal, it
    /// is not an element this component captures.
    /// </summary>
    private string MenuId => $"{Id ?? _generatedId}-menu";

    /// <summary>
    /// One fragment for the whole life of the component: the portal renders it far from here, and it
    /// reads the current items each time it runs.
    /// </summary>
    private RenderFragment Popup => _popupFragment ??= builder => LyraMenuController.BuildMenuList(
        builder,
        this,
        MenuId,
        "lyra-menu lyra-context-menu__popup",
        LocalizeOr(MenuLabel, "ContextMenuLabel"),
        LyraDensityAttribute.Of(Density),
        this,
        ChildContent,
        HandleMenuKeyDownAsync);

    /// <inheritdoc />
    protected override void OnParametersSet()
    {
        base.OnParametersSet();
        Menu.SyncPortal();
    }

    /// <summary>Opens at the pointer; a right-click while open moves the menu there.</summary>
    private Task OpenAtPointerAsync(MouseEventArgs args) => OpenAsync(args.ClientX, args.ClientY);

    private Task OpenAsync(double? x, double? y)
    {
        if (Disabled)
        {
            return Task.CompletedTask;
        }

        return Menu.OpenAsync(focusLast: false, x, y);
    }

    Task ILyraMenu.CloseAsync(bool restoreFocus) => CloseAsync(restoreFocus);

    private Task CloseAsync(bool restoreFocus) => Menu.CloseAsync(restoreFocus);

    /// <summary>From the keyboard, the menu opens under its trigger.</summary>
    private Task HandleTriggerKeyDownAsync(KeyboardEventArgs args) => args.Key is "ContextMenu" || (args.ShiftKey && args.Key == "F10")
        ? OpenAsync(null, null)
        : Task.CompletedTask;

    private Task HandleMenuKeyDownAsync(KeyboardEventArgs args) => Menu.HandleMenuKeyAsync(args, MenuId, CloseAsync);

    /// <inheritdoc />
    protected override Task OnAfterRenderAsync(bool firstRender) =>
        Menu.SyncAsync(IsOpen, MenuId, _trigger, LyraMenuPlacement.Pointer);

    /// <summary>Takes the menu out of the portal and detaches the script.</summary>
    public async ValueTask DisposeAsync()
    {
        await Menu.DisposeAsync();

        GC.SuppressFinalize(this);
    }
}

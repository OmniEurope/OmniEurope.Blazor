namespace LyraEuropa.Blazor.Components;

/// <summary>
/// The "⋮" menu of a row, a card or a page header: a borderless three-dot button that opens a vertical
/// list of <see cref="LyraMenuItem"/>, each an icon and a label. The trigger opens and closes the menu
/// on its own click, ArrowDown or ArrowUp open it on its first or last item; in the menu the arrows,
/// Home and End move through the items, Escape closes and gives the focus back to the trigger, Tab
/// closes and goes on to the next control, a press outside closes. The menu stays whole inside the
/// window, to the side or above the trigger when there is no room.
/// </summary>
public partial class LyraOverflowMenu
{
    private readonly string _generatedId = $"lyra-overflow-menu-{Guid.NewGuid():N}";
    private ElementReference _root;
    private LyraMenuController? _menu;
    private RenderFragment? _popupFragment;

    [CascadingParameter]
    private LyraOverlayCoordinator? Coordinator { get; set; }

    /// <summary>The actions, <see cref="LyraMenuItem"/> in the order they are listed.</summary>
    [Parameter, EditorRequired]
    public RenderFragment? ChildContent { get; set; }

    /// <summary>Accessible name and tooltip of the trigger. Null, the default, is the localized "More actions".</summary>
    [Parameter]
    public string? Label { get; set; }

    /// <summary>Accessible name of the open menu. Null, the default, repeats the trigger's <see cref="Label"/>.</summary>
    [Parameter]
    public string? MenuLabel { get; set; }

    /// <summary>Size of the trigger; in a data grid row, the row gives it the badge height whatever this says.</summary>
    [Parameter]
    public LyraControlSize Size { get; set; } = LyraControlSize.Medium;

    /// <summary>Disables the trigger: the menu does not open.</summary>
    [Parameter]
    public bool Disabled { get; set; }

    /// <summary>
    /// Whether the menu is open, for a host that controls it (<c>@bind-Open</c>). Null, the default,
    /// leaves the menu its own state.
    /// </summary>
    [Parameter]
    public bool? Open { get; set; }

    /// <summary>Raised with the new state when the menu opens or closes, whether the host controls it or not.</summary>
    [Parameter]
    public EventCallback<bool> OpenChanged { get; set; }

    private LyraMenuController Menu => _menu ??= new LyraMenuController(
        JavaScript,
        new LyraMenuPortalBinding(this, LyraPortalKind.OverflowMenu, () => Coordinator, () => Popup, () => Open, () => OpenChanged, StateHasChanged, InvokeAsync));

    private bool IsOpen => Menu.IsOpen();

    private string EffectiveLabel => LocalizeOr(Label, "MoreActions");

    private string MenuId => $"{Id ?? _generatedId}-menu";

    /// <summary>One fragment for the life of the component: the portal renders it far from here.</summary>
    private RenderFragment Popup => _popupFragment ??= builder => LyraMenuController.BuildMenuList(
        builder,
        this,
        MenuId,
        "lyra-menu lyra-overflow-menu__popup",
        string.IsNullOrWhiteSpace(MenuLabel) ? EffectiveLabel : MenuLabel,
        null,
        this,
        ChildContent,
        HandleMenuKeyDownAsync);

    /// <inheritdoc />
    protected override void OnParametersSet()
    {
        base.OnParametersSet();
        Menu.SyncPortal();
    }

    private bool OpenBlocked => Disabled;

    private Task ToggleAsync() => Menu.ToggleFromTriggerAsync(OpenBlocked);

    /// <summary>
    /// Closes the menu. <paramref name="restoreFocus"/> gives the focus back to the trigger at once, so
    /// a dialog the chosen action opens next finds it there and gives it back when it closes.
    /// </summary>
    Task ILyraMenu.CloseAsync(bool restoreFocus) => CloseAsync(restoreFocus);

    private Task CloseAsync(bool restoreFocus) => Menu.CloseAsync(restoreFocus);

    private Task HandleTriggerKeyDownAsync(KeyboardEventArgs args) => Menu.HandleTriggerKeyAsync(args, OpenBlocked);

    private Task HandleMenuKeyDownAsync(KeyboardEventArgs args) => Menu.HandleMenuKeyAsync(args, MenuId, CloseAsync);

    /// <inheritdoc />
    protected override Task OnAfterRenderAsync(bool firstRender) =>
        Menu.SyncAsync(IsOpen, MenuId, _root, LyraMenuPlacement.End);

    /// <summary>Takes the menu out of the portal and detaches the script.</summary>
    public async ValueTask DisposeAsync()
    {
        await Menu.DisposeAsync();

        GC.SuppressFinalize(this);
    }
}

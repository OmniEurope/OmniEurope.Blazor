
namespace LyraEuropa.Blazor.Components;

/// <summary>
/// The context menu of an <see cref="LyraHtmlEditor"/>: the package's one menu engine
/// (<see cref="LyraMenuController"/>, <c>lyra-focus.js</c>) opened at the pointer over the visual surface
/// and drawn in place around its <see cref="LyraMenuItem"/> rows, which close it when chosen.
/// </summary>
internal sealed class HtmlEditorContextMenu(IHtmlEditorHost owner, IJSRuntime javaScript, Func<string> label) : ILyraMenu, IAsyncDisposable
{
    private LyraMenuController? _controller;
    private RenderFragment<RenderFragment>? _list;
    private double _x;
    private double _y;

    /// <summary>The identifier of the <c>role="menu"</c> element.</summary>
    internal string MenuId => owner.SurfaceId + "-menu";

    private LyraMenuController Controller => _controller ??= new LyraMenuController(
        javaScript,
        restoreFocus => owner.DispatchAsync(() => CloseAsync(restoreFocus)));

    /// <summary>Whether the menu is open over the visual face. The editor creates the menu only to open it.</summary>
    internal bool IsOpen => owner.CurrentMode == LyraHtmlEditorMode.Visual && Controller.IsOpen(null);

    /// <summary>The <c>role="menu"</c> list around the given rows, drawn by the shared engine.</summary>
    internal RenderFragment<RenderFragment> List => _list ??= items => builder => LyraMenuController.BuildMenuList(
        builder,
        owner,
        MenuId,
        "lyra-menu lyra-html-editor__menu",
        label(),
        null,
        this,
        items,
        HandleKeyAsync);

    /// <summary>Opens the menu at this point of the viewport, its first item focused.</summary>
    internal Task OpenAsync(double x, double y)
    {
        (_x, _y) = (x, y);
        Controller.RequestPlacement(focusLast: false, x, y);
        return Controller.SetOpenAsync(true, null, default, owner.Rerender);
    }

    /// <summary>
    /// Places the open menu again at the point it opened at, once its rows changed (a proofreader's corrections came):
    /// grown since, it would otherwise run past the window.
    /// </summary>
    internal void Replace()
    {
        if (IsOpen)
        {
            Controller.RequestPlacement(focusLast: false, _x, _y);
        }
    }

    /// <summary>
    /// Closes the menu; the focus goes back to the surface with <paramref name="restoreFocus"/>. Corrections still
    /// being asked for are no longer wanted.
    /// </summary>
    public Task CloseAsync(bool restoreFocus)
    {
        owner.CancelProofreadingSuggestions();
        return Controller.SetOpenAsync(false, null, default, owner.Rerender, restoreFocus);
    }

    /// <summary>Brings the script in line with the menu's open state, placed at the pointer. Called after each render.</summary>
    internal async Task SyncAsync()
    {
        if (_controller is not null)
        {
            await _controller.SyncAsync(IsOpen, MenuId, owner.SurfaceElement, LyraMenuPlacement.Pointer);
        }
    }

    private Task HandleKeyAsync(KeyboardEventArgs args) => Controller.HandleMenuKeyAsync(args, MenuId, CloseAsync);

    /// <summary>Detaches the script from a menu still open and releases its module; a lost circuit is ignored there.</summary>
    public async ValueTask DisposeAsync()
    {
        if (_controller is not null)
        {
            await _controller.DisposeAsync();
        }
    }
}

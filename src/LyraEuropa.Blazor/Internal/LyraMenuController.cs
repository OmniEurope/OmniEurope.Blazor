using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;

namespace LyraEuropa.Blazor.Components;

/// <summary>
/// The one menu engine of the package, shared by <see cref="Components.LyraOverflowMenu"/>,
/// <see cref="Components.LyraContextMenu"/>, <see cref="Components.LyraSplitButton"/> and
/// <see cref="Components.LyraProfileMenu"/>. It keeps the open state of a menu that the host does not
/// control (<c>Open</c> left null), draws the <c>role="menu"</c> surface with its items, routes the
/// keys of the open menu (arrows, Home and End move, Escape closes and gives the focus back to the
/// trigger, Tab closes and goes on from the trigger) and drives the script of <c>lyra-focus.js</c>
/// (<c>openMenu</c>, <c>closeMenu</c>, <c>moveMenuFocus</c>), which places the menu inside the window,
/// focuses its first or last item and reports a press outside.
/// </summary>
internal sealed class LyraMenuController : IAsyncDisposable
{
    private readonly IJSRuntime _javaScript;
    private readonly Func<bool, Task> _dismissAsync;
    private readonly LyraMenuPortalBinding? _portal;
    private Task<IJSObjectReference>? _import;
    private IJSObjectReference? _module;
    // 1 once the module is released: set first and atomically, so two loads that end together on two
    // threads release it once, even when the later one keeps it again after the first released it.
    private int _released;
    private DotNetObjectReference<DismissInterop>? _reference;
    private bool _internalOpen;
    private bool _shown;
    private bool _placementPending;
    private bool _closeRequested;
    private bool _focusLast;
    private double? _x;
    private double? _y;
    private bool _disposed;

    /// <param name="javaScript">The runtime the script is imported through.</param>
    /// <param name="dismissAsync">Closes the menu when the script reports a press outside it; the argument says whether the focus goes back to the trigger.</param>
    internal LyraMenuController(IJSRuntime javaScript, Func<bool, Task> dismissAsync)
    {
        _javaScript = javaScript;
        _dismissAsync = dismissAsync;
    }

    /// <param name="javaScript">The runtime the script is imported through.</param>
    /// <param name="portal">The owner that keeps the menu in the overlay portal; a press outside closes the menu on its renderer.</param>
    internal LyraMenuController(IJSRuntime javaScript, LyraMenuPortalBinding portal)
    {
        _javaScript = javaScript;
        _portal = portal;
        _dismissAsync = restoreFocus => portal.Dispatch(() => CloseAsync(restoreFocus));
    }

    /// <summary>The key the script files this menu under.</summary>
    internal string Key { get; } = $"lyra-menu-{Guid.NewGuid():N}";

    /// <summary>Whether the menu is open: <paramref name="controlled"/> when the host sets it, else the menu's own state.</summary>
    internal bool IsOpen(bool? controlled) => controlled ?? _internalOpen;

    /// <summary>
    /// Asks the next render to place the menu and focus an item: the last one with
    /// <paramref name="focusLast"/>, else the first; at (<paramref name="x"/>, <paramref name="y"/>)
    /// for a menu opened at the pointer. Also moves a menu already open.
    /// </summary>
    internal void RequestPlacement(bool focusLast, double? x = null, double? y = null)
    {
        _placementPending = true;
        _closeRequested = false;
        _focusLast = focusLast;
        _x = x;
        _y = y;
    }

    /// <summary>Whether the menu is open, as its owner sets it or as its own state says.</summary>
    internal bool IsOpen() => IsOpen(_portal!.Open);

    /// <summary>
    /// Shows the menu in the overlay portal while it is open and takes it out once closed; the
    /// portal entry closes the menu without giving the focus back when it is dismissed from outside.
    /// </summary>
    internal void SyncPortal()
    {
        var portal = _portal!;
        if (IsOpen())
        {
            portal.Coordinator?.Register(portal.Owner, portal.Kind, portal.Popup, () => CloseAsync(restoreFocus: false));
        }
        else
        {
            portal.Coordinator?.Unregister(portal.Owner);
        }
    }

    /// <summary>Asks for the placement (see <see cref="RequestPlacement"/>), then opens the menu.</summary>
    internal Task OpenAsync(bool focusLast, double? x = null, double? y = null)
    {
        RequestPlacement(focusLast, x, y);
        return SetOpenAsync(true, _portal!.Open, _portal.OpenChanged, Refresh);
    }

    /// <summary>
    /// Closes the menu. <paramref name="restoreFocus"/> gives the focus back to the trigger at once, so
    /// a dialog the chosen action opens next finds it there and gives it back when it closes.
    /// </summary>
    internal Task CloseAsync(bool restoreFocus) =>
        SetOpenAsync(false, _portal!.Open, _portal.OpenChanged, Refresh, restoreFocus);

    /// <summary>
    /// The trigger's click: closes an open menu and gives the focus back to the trigger, or opens it
    /// on its first item unless <paramref name="blocked"/> (a disabled or busy trigger).
    /// </summary>
    internal Task ToggleFromTriggerAsync(bool blocked) =>
        IsOpen() ? CloseAsync(restoreFocus: true) : OpenFromTriggerAsync(blocked, focusLast: false);

    /// <summary>
    /// The trigger's keys: ArrowDown or ArrowUp open a closed menu on its first or last item, unless
    /// <paramref name="blocked"/>; any other key does nothing.
    /// </summary>
    internal Task HandleTriggerKeyAsync(KeyboardEventArgs args, bool blocked) => !IsOpen() && args.Key is "ArrowDown" or "ArrowUp"
        ? OpenFromTriggerAsync(blocked, focusLast: args.Key == "ArrowUp")
        : Task.CompletedTask;

    private Task OpenFromTriggerAsync(bool blocked, bool focusLast) => blocked ? Task.CompletedTask : OpenAsync(focusLast);

    private void Refresh()
    {
        SyncPortal();
        _portal!.Render();
    }

    /// <summary>
    /// Opens or closes the menu. Closing gives the script its last word first (so the focus is back
    /// on the trigger when an action chosen in the menu runs); the menu's own state then follows
    /// unless the host controls it, <paramref name="refresh"/> lets the owner re-render and update
    /// its portal entry, and <paramref name="changed"/> is raised when the state changed.
    /// </summary>
    internal async Task SetOpenAsync(bool open, bool? controlled, EventCallback<bool> changed, Action refresh, bool restoreFocus = false)
    {
        if (!open)
        {
            await HideAsync(restoreFocus);

            // A host that controls the menu closes it on its next render; until then the menu is
            // still drawn and must not be handed back to the script.
            _closeRequested = controlled is not null;
        }

        if (open == IsOpen(controlled))
        {
            refresh();
            return;
        }

        if (controlled is null)
        {
            _internalOpen = open;
        }

        refresh();
        await changed.InvokeAsync(open);
    }

    /// <summary>
    /// Called after each render of the owner: opens the script on a menu newly drawn or asked to move,
    /// closes it on a menu the host closed through <c>Open</c>.
    /// </summary>
    internal async Task SyncAsync(bool open, string menuId, ElementReference anchor, LyraMenuPlacement placement, bool closeOnOutsideClick = true)
    {
        if (_disposed)
        {
            return;
        }

        if (!open)
        {
            _closeRequested = false;
        }

        if (open && !_closeRequested && (!_shown || _placementPending))
        {
            var module = await LoadModuleAsync();
            if (_disposed)
            {
                // Removed while the script loaded: it is released here, and nothing is opened.
                await ReleaseModuleAsync(module);
                return;
            }

            _shown = true;
            _placementPending = false;
            _reference ??= DotNetObjectReference.Create(new DismissInterop(_dismissAsync));
            await module.InvokeVoidAsync(
                "openMenu",
                menuId,
                Key,
                anchor,
                placement.ToString().ToLowerInvariant(),
                _x,
                _y,
                _focusLast,
                closeOnOutsideClick,
                _reference);
        }
        else if (!open && _shown)
        {
            await HideAsync(restoreFocus: false);
        }
    }

    /// <summary>The script module, imported once however many renders ask for it while it loads.</summary>
    private async Task<IJSObjectReference> LoadModuleAsync()
    {
        var import = _import ??= LyraScriptModule.ImportAsync(_javaScript, LyraModules.Focus).AsTask();
        try
        {
            var loaded = await import;

            // Released by a call that arrived first: the module is not kept again, so it is never released twice.
            return Volatile.Read(ref _released) == 1 ? loaded : _module ??= loaded;
        }
        catch
        {
            // Only a success is kept: the next render tries again.
            if (ReferenceEquals(_import, import))
            {
                _import = null;
            }

            throw;
        }
    }

    /// <summary>
    /// Releases the script module once, whoever asks first; a lost circuit is ignored. One import
    /// serves every load, so the <paramref name="module"/> each caller holds is the only one there is.
    /// </summary>
    private async Task ReleaseModuleAsync(IJSObjectReference module)
    {
        if (Interlocked.Exchange(ref _released, 1) == 1)
        {
            return;
        }

        Volatile.Write(ref _module, null);
        // A lost circuit already took the module with it: nothing is left to release.
        _ = await ScriptCall.ReleaseAsync(() => module.DisposeAsync().AsTask());
    }

    /// <summary>
    /// The keys of the open menu: the arrows, Home and End move between its items, Escape closes it
    /// and gives the focus back to the trigger, Tab closes it and the focus goes on from the trigger.
    /// </summary>
    internal async Task HandleMenuKeyAsync(KeyboardEventArgs args, string menuId, Func<bool, Task> closeAsync)
    {
        switch (args.Key)
        {
            case "ArrowDown" or "ArrowUp" or "Home" or "End":
                if (_module is not null)
                {
                    await _module.InvokeVoidAsync("moveMenuFocus", menuId, args.Key);
                }

                break;
            case "Escape":
                await closeAsync(true);
                break;
            case "Tab":
                await closeAsync(false);
                break;
        }
    }

    /// <summary>
    /// Draws the <c>role="menu"</c> list: named by <paramref name="label"/>, focusable by script only,
    /// its keys routed to <paramref name="onKeyDown"/> and kept from the trigger it may sit in, the
    /// items given <paramref name="menu"/> to close it once chosen.
    /// </summary>
    internal static void BuildMenuList(
        RenderTreeBuilder builder,
        object receiver,
        string menuId,
        string cssClass,
        string label,
        string? density,
        ILyraMenu menu,
        RenderFragment? items,
        Func<KeyboardEventArgs, Task> onKeyDown)
    {
        builder.OpenElement(0, "div");
        builder.AddAttribute(1, "id", menuId);
        builder.AddAttribute(2, "class", cssClass);
        builder.AddAttribute(3, "role", "menu");
        builder.AddAttribute(4, "aria-label", label);
        builder.AddAttribute(5, "tabindex", "-1");
        // Carried by the menu itself: in the overlay portal it no longer sits inside its component.
        builder.AddAttribute(6, "data-lyra-density", density);
        builder.AddAttribute(7, "onkeydown", EventCallback.Factory.Create<KeyboardEventArgs>(receiver, onKeyDown));
        // Drawn in place, the menu sits inside its component: one key must not be handled twice.
        builder.AddEventStopPropagationAttribute(8, "onkeydown", true);
        builder.OpenComponent<CascadingValue<ILyraMenu>>(9);
        builder.AddComponentParameter(10, nameof(CascadingValue<ILyraMenu>.Value), menu);
        builder.AddComponentParameter(11, nameof(CascadingValue<ILyraMenu>.IsFixed), true);
        builder.AddComponentParameter(12, nameof(CascadingValue<ILyraMenu>.ChildContent), items);
        builder.CloseComponent();
        builder.CloseElement();
    }

    /// <summary>Tells the script the menu is gone, once; the focus goes back to the trigger with <paramref name="restoreFocus"/>, or when it was still in the menu.</summary>
    private async Task HideAsync(bool restoreFocus)
    {
        if (!_shown || _module is not { } module)
        {
            return;
        }

        _shown = false;
        // A lost circuit takes the menu with it: there is nothing left to close.
        _ = await ScriptCall.RunAsync(() => module.InvokeVoidAsync("closeMenu", Key, restoreFocus).AsTask());
    }

    /// <summary>Detaches the script from a menu still open and releases the module.</summary>
    public async ValueTask DisposeAsync()
    {
        // Several releases in turn: the limit is that of the whole disposal, not of each of them.
        _ = await ScriptCall.WithinLimitAsync(DisposeScriptsAsync);
    }

    private async Task DisposeScriptsAsync()
    {
        _portal?.Coordinator?.Unregister(_portal.Owner);
        _disposed = true;
        if (_module is { } module)
        {
            if (_shown)
            {
                // A lost circuit takes the open menu with it: the release below still runs.
                _ = await ScriptCall.ReleaseAsync(() => module.InvokeVoidAsync("closeMenu", Key, false).AsTask());
            }

            await ReleaseModuleAsync(module);
        }

        _shown = false;
        _reference?.Dispose();
    }

    /// <summary>What the script calls when a press outside closes the menu.</summary>
    private sealed class DismissInterop(Func<bool, Task> dismissAsync)
    {
        [JSInvokable("LyraMenu.Dismiss")]
        public Task DismissAsync(bool restoreFocus) => dismissAsync(restoreFocus);
    }
}

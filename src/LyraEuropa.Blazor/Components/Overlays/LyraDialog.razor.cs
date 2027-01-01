namespace LyraEuropa.Blazor.Components;

/// <summary>
/// A dialog: a titled panel over a veil that stops the pointer from reaching the page and keeps the Tab
/// key inside the panel (modal, the default; <c>aria-modal="true"</c>), or a modeless window with
/// <see cref="Modal"/> off. The rest of the page is not made inert (no <c>inert</c> attribute is set on it): the
/// trap holds as long as the focus is inside the dialog, and only a dialog covered by a later dialog of
/// <see cref="LyraOverlayService"/> is made inert and hidden from assistive technology. It closes by its
/// close button, Escape and a press on the veil while <see cref="Dismissible"/>, and gives the focus back
/// to what had it when it opened.
/// </summary>
public partial class LyraDialog
{
    private readonly string _focusKey = $"dialog-{Guid.NewGuid():N}";
    private readonly string _generatedId = $"lyra-dialog-{Guid.NewGuid():N}";
    private ElementReference _dialog;
    private IJSObjectReference? _focusModule;
    private IJSObjectReference? _dialogModule;
    private bool _focusActivated;
    private bool _attached;
    private bool _closeAsked;
    private bool _disposed;
    private string? _appliedWidth;

    /// <summary>False opens a modeless window: no veil and no focus trap, and the page stays usable.</summary>
    [Parameter] public bool Modal { get; set; } = true;

    /// <summary>Capture the current text scale and density until this window closes.</summary>
    [Parameter] public bool FreezeScale { get; set; }

    /// <summary>Whether the dialog is shown; the host owns it (<c>@bind-Open</c>).</summary>
    [Parameter]
    public bool Open { get; set; }

    /// <summary>Raised with false when the reader closes the dialog (close button, Escape, veil).</summary>
    [Parameter]
    public EventCallback<bool> OpenChanged { get; set; }

    /// <summary>The title, the heading that names the dialog.</summary>
    [Parameter, EditorRequired]
    public string Title { get; set; } = string.Empty;

    /// <summary>
    /// What the title heading shows in place of <see cref="Title"/> (an icon next to the text, a
    /// badge). It stays inside the heading that names the dialog, so it must carry readable text.
    /// Null shows <see cref="Title"/>, as before.
    /// </summary>
    [Parameter]
    public RenderFragment? TitleContent { get; set; }

    /// <summary>Accessible name and tooltip of the close button. Null, the default, is the localized "Close".</summary>
    [Parameter]
    public string? CloseLabel { get; set; }

    private string EffectiveCloseLabel => LocalizeOr(CloseLabel, "Close");

    /// <summary>Whether a press on the veil closes a dismissible dialog. True by default.</summary>
    [Parameter]
    public bool CloseOnBackdrop { get; set; } = true;

    /// <summary>
    /// Whether the reader can dismiss the dialog. True by default: the close button, Escape and the
    /// veil (see <see cref="CloseOnBackdrop"/>) close it. False removes the close button, ignores
    /// Escape and the veil, and announces the panel as an <c>alertdialog</c> described by its content:
    /// only the host, through <see cref="Open"/>, closes it. Focus stays trapped inside a modal one;
    /// with nothing focusable in its content, the panel itself takes the focus.
    /// </summary>
    [Parameter]
    public bool Dismissible { get; set; } = true;

    /// <summary>
    /// Draws the close button of a dismissible dialog. True by default; false leaves Escape and the
    /// veil to close it. A modal dialog puts the focus on this button when it opens, unless
    /// <see cref="InitialFocus"/> says otherwise.
    /// </summary>
    [Parameter]
    public bool ShowClose { get; set; } = true;

    /// <summary>
    /// Where the focus goes when the dialog opens. <see cref="LyraDialogInitialFocus.CloseButton"/> by
    /// default, as before; <see cref="LyraDialogInitialFocus.Panel"/> focuses the panel itself so that
    /// nothing looks selected until the reader clicks or presses Tab;
    /// <see cref="LyraDialogInitialFocus.FirstFocusable"/> focuses the first field or button of the content.
    /// </summary>
    [Parameter]
    public LyraDialogInitialFocus InitialFocus { get; set; }

    // The script's name of the initial focus; null for the close button keeps the calls it always made.
    private string? InitialFocusTarget => InitialFocus switch
    {
        LyraDialogInitialFocus.Panel => "panel",
        LyraDialogInitialFocus.FirstFocusable => "content",
        _ => null
    };

    // The panel takes the focus itself when it is not dismissible (nothing else may be focusable) or when asked to.
    private string? PanelTabIndex => !Dismissible || InitialFocus == LyraDialogInitialFocus.Panel ? "-1" : null;

    /// <summary>Lets the reader move the dialog by its header.</summary>
    [Parameter]
    public bool Draggable { get; set; }

    /// <summary>Lets the reader resize the dialog by its corner.</summary>
    [Parameter]
    public bool Resizable { get; set; }

    /// <summary>
    /// How wide the dialog may grow. <see cref="LyraDialogSize.Medium"/> by default, the 40rem it
    /// always had; every size stays capped by the viewport, and full width below a 40rem viewport.
    /// </summary>
    [Parameter]
    public LyraDialogSize Size { get; set; }

    /// <summary>
    /// A free width, in place of <see cref="Size"/>: a positive number followed by <c>px</c>, <c>rem</c>,
    /// <c>em</c>, <c>ch</c>, <c>vw</c> or <c>%</c> (<c>30rem</c>, <c>500px</c>). Like every size it is a
    /// ceiling capped by the viewport, so a narrow screen still gets a full-width dialog. The page's
    /// policy forbids a <c>style</c> attribute, so the dialog script writes it as a custom property once
    /// the dialog is drawn; the dialog stays transparent until then (a second at most, then at the
    /// 40rem width if no script answers). Null, the default, leaves <see cref="Size"/> in charge and
    /// loads no script for it.
    /// </summary>
    /// <exception cref="ArgumentException">The value is not such a length.</exception>
    [Parameter]
    public string? Width { get; set; }

    /// <summary>
    /// What the dialog is for: <see cref="LyraTone.Accent"/> for a form, <see cref="LyraTone.Warning"/>
    /// for a question that is hard to undo, <see cref="LyraTone.Danger"/> for what is lost for good.
    /// The title is led by a round mark, on the tint of the intention, carrying the glyph of the
    /// severity of the same name (the information glyph for Accent), the glyph of
    /// <see cref="LyraAlert"/> and <see cref="LyraNotification"/>; the header and the footer stay
    /// neutral. <see cref="LyraTone.Neutral"/>, the default, draws no mark.
    /// </summary>
    [Parameter]
    public LyraTone Intent { get; set; } = LyraTone.Neutral;

    /// <summary>
    /// The icon of the intention mark, in place of the glyph <see cref="Intent"/> brings; decorative,
    /// the title names the dialog. Shown only with an intention other than <see cref="LyraTone.Neutral"/>:
    /// without one there is no mark to hold it.
    /// </summary>
    [Parameter]
    public RenderFragment? Icon { get; set; }

    /// <summary>The body of the dialog.</summary>
    [Parameter]
    public RenderFragment? ChildContent { get; set; }

    /// <summary>The footer, in general the action buttons, at its end. Null, the default, draws no footer.</summary>
    [Parameter]
    public RenderFragment? FooterContent { get; set; }

    private string EffectiveId => Id ?? _generatedId;
    private string TitleId => $"{EffectiveId}-title";
    private string ContentId => $"{EffectiveId}-content";

    // Medium carries no modifier: the base rule is its width, so a dialog that never set a size
    // renders exactly the classes it always had.
    private string? SizeClass => Width is not null ? "lyra-dialog--width" : Size switch
    {
        LyraDialogSize.Small => "lyra-dialog--small",
        LyraDialogSize.Large => "lyra-dialog--large",
        LyraDialogSize.ExtraLarge => "lyra-dialog--xlarge",
        LyraDialogSize.FullWidth => "lyra-dialog--full",
        _ => null
    };

    // Neutral carries no modifier either: a dialog without an intention keeps its markup and its classes.
    private string? IntentClass => Intent == LyraTone.Neutral
        ? null
        : $"lyra-dialog--intent-{Intent.ToString().ToLowerInvariant()}";

    private string IntentGlyph => LyraSeverityGlyph.For(Intent);

    /// <summary>Checks <see cref="Width"/> before anything is drawn with it.</summary>
    /// <exception cref="ArgumentException"><see cref="Width"/> is not a number followed by px, rem, em, ch, vw or %.</exception>
    protected override void OnParametersSet()
    {
        base.OnParametersSet();
        DialogWidth.Validate(Width, nameof(Width));
    }

    private async Task CloseAsync()
    {
        // The host owns Open and may refuse: the focus is given back by the render that closes the dialog, or by its
        // disposal, never here. The render that follows this event tells which (SyncFocusAsync).
        await OpenChanged.InvokeAsync(false);
        _closeAsked = true;
    }

    /// <summary>
    /// Loads the focus script on the first render. When the dialog opens, attaches dragging and the frozen
    /// scale if asked for, and moves focus into it: a modal traps it, a modeless window lets Tab leave.
    /// When it closes, detaches them and gives focus back to where it was before the dialog opened.
    /// </summary>
    /// <param name="firstRender">True on the first render of the component.</param>
    /// <returns>A task that completes once the script calls are done.</returns>
    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        // A circuit lost while the dialog opens takes the page with it: nothing is left to set up there.
        _ = await ScriptCall.RunAsync(() => SyncScriptsAsync(firstRender), () => _disposed);
    }

    private async Task SyncScriptsAsync(bool firstRender)
    {
        if (firstRender)
        {
            var module = await LyraScriptModule.ImportAsync(JavaScript, LyraModules.Focus);
            if (_disposed)
            {
                // Removed while the script loaded: nothing may be activated for a dialog that is gone.
                await module.DisposeAsync();
                return;
            }

            _focusModule = module;
        }

        if (_disposed)
        {
            return;
        }

        // The free width first: the frozen scale and the focus then see the dialog at its own size.
        await SyncWidthAsync();
        await SyncAttachmentAsync();

        // On Blazor Server a later render can run while the first one still awaits the focus module:
        // it has no module yet and leaves the focus to the first render, which syncs it once loaded.
        if (_focusModule is { } focus && !_disposed)
        {
            await SyncFocusAsync(focus);
        }
    }

    /// <summary>Writes the free width on an open dialog when it changed; a closed dialog forgets it.</summary>
    private async Task SyncWidthAsync()
    {
        if (!Open)
        {
            // Closed, the panel is gone: the next opening draws a new one, without the property.
            _appliedWidth = null;
            return;
        }

        if (string.Equals(Width, _appliedWidth, StringComparison.Ordinal))
        {
            return;
        }

        if (await DialogModuleAsync() is not { } module)
        {
            return;
        }

        if (Width is null) await module.InvokeVoidAsync("clearWidth", _dialog);
        else await module.InvokeVoidAsync("setWidth", _dialog, Width);
        _appliedWidth = Width;
    }

    /// <summary>The dialog script, loaded once; null, with the module released, when the dialog went meanwhile.</summary>
    private async Task<IJSObjectReference?> DialogModuleAsync()
    {
        if (_dialogModule is not null)
        {
            return _dialogModule;
        }

        var module = await LyraScriptModule.ImportAsync(JavaScript, LyraModules.Dialog);
        if (_disposed || _dialogModule is not null)
        {
            await module.DisposeAsync();
            return _disposed ? null : _dialogModule;
        }

        return _dialogModule = module;
    }

    /// <summary>Attaches dragging and the frozen scale when the dialog opens with them, detaches them when it closes.</summary>
    private async Task SyncAttachmentAsync()
    {
        if (Open && !_attached && (Draggable || FreezeScale))
        {
            if (await DialogModuleAsync() is not { } module)
            {
                return;
            }

            await module.InvokeVoidAsync("attach", _dialog);
            if (FreezeScale) await module.InvokeVoidAsync("freezeScale", _dialog);
            _attached = true;
        }
        else if (!Open && _attached)
        {
            // Attached only once the module was loaded.
            await _dialogModule!.InvokeVoidAsync("detach", _dialog);
            _attached = false;
        }
    }

    /// <summary>
    /// Moves focus into the dialog as it opens (a modal traps it, a modeless window lets Tab leave), and
    /// gives it back to where it was when it closes. A modal the host kept open after a request to close it
    /// takes back a focus the press on the veil had moved to the page.
    /// </summary>
    private async Task SyncFocusAsync(IJSObjectReference focus)
    {
        var keptOpen = _closeAsked && Open && Modal;
        _closeAsked = false;
        if (Open && !_focusActivated)
        {
            _focusActivated = true;

            // A backdrop that closes nothing must not take focus out of the trap either. Only such a
            // dialog passes the flag: a dialog whose backdrop closes it makes the call it always made.
            // The initial focus is passed only when it is not the close button, so a default dialog
            // makes the calls it always made.
            var holdBackdrop = !(CloseOnBackdrop && Dismissible);
            if (!Modal)
            {
                if (InitialFocusTarget is { } target) await focus.InvokeVoidAsync("activateWindow", _dialog, _focusKey, target);
                else await focus.InvokeVoidAsync("activateWindow", _dialog, _focusKey);
            }
            else if (InitialFocusTarget is { } target)
            {
                await focus.InvokeVoidAsync("activateDialog", _dialog, _focusKey, holdBackdrop, target);
            }
            else if (!holdBackdrop)
            {
                await focus.InvokeVoidAsync("activateDialog", _dialog, _focusKey);
            }
            else
            {
                await focus.InvokeVoidAsync("activateDialog", _dialog, _focusKey, true);
            }
        }
        else if (!Open && _focusActivated)
        {
            _focusActivated = false;
            await focus.InvokeVoidAsync("restoreFocus", _focusKey);
        }
        else if (keptOpen)
        {
            await focus.InvokeVoidAsync("keepFocus", _focusKey);
        }
    }

    private Task HandleBackdropAsync() => CloseOnBackdrop && Dismissible ? CloseAsync() : Task.CompletedTask;
    private async Task HandleKeyDownAsync(KeyboardEventArgs args)
    {
        if (args.Key == "Escape" && Dismissible)
        {
            await CloseAsync();
        }
    }

    private Task FocusFirstAsync(FocusEventArgs _) => FocusBoundaryAsync(last: false);
    private Task FocusLastAsync(FocusEventArgs _) => FocusBoundaryAsync(last: true);

    private async Task FocusBoundaryAsync(bool last)
    {
        if (_focusModule is { } focus)
        {
            _ = await ScriptCall.RunAsync(async () => await focus.InvokeVoidAsync("focusBoundary", _dialog, last), () => _disposed);
        }
    }

    /// <summary>Gives the focus back and detaches the scripts of a dialog still open.</summary>
    public async ValueTask DisposeAsync()
    {
        // Several releases in turn: the limit is that of the whole disposal, not of each of them.
        _ = await ScriptCall.WithinLimitAsync(DisposeScriptsAsync);
        GC.SuppressFinalize(this);
    }

    private async Task DisposeScriptsAsync()
    {
        _disposed = true;
        if (_focusModule is not null)
        {
            // A lost circuit takes the page with it: there is nothing left to do.
            _ = await ScriptCall.ReleaseAsync(async () =>
            {
                await _focusModule.InvokeVoidAsync("restoreFocus", _focusKey);
                await _focusModule.DisposeAsync();
            });
        }

        if (_dialogModule is not null)
        {
            // A lost circuit takes the page with it: there is nothing left to do.
            _ = await ScriptCall.ReleaseAsync(async () =>
            {
                await _dialogModule.InvokeVoidAsync("detach", _dialog);
                await _dialogModule.DisposeAsync();
            });
        }
    }
}

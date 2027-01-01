using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

namespace LyraEuropa.Blazor.Components;

/// <summary>
/// An HTML editor with two faces: the formatted document edited in place, and its source. The value
/// is always sanitised with an allow-list (HtmlSanitizer), whichever face produced it.
/// </summary>
/// <remarks>
/// The toolbar is a list of <see cref="LyraHtmlEditorCommand"/>: <see cref="Commands"/> replaces the
/// default one, which is <see cref="LyraHtmlEditorCommands.Default"/>. The visual face is driven by
/// <c>lyra-html-editor.js</c>, which never writes a style attribute; the source face keeps the
/// textarea and the tag wrapping this component always had. <see cref="Sheet"/>,
/// <see cref="ShowStatusBar"/> and <see cref="LyraHtmlEditorCommands.Document"/> make it a light word
/// processor: a sheet of paper, live word and character counts, and export to HTML and plain text.
/// </remarks>
public partial class LyraHtmlEditor : IHtmlEditorHost
{
    private readonly HtmlEditorHistory _undo = new();
    private readonly HtmlEditorHistory _redo = new();
    private readonly string _generatedId = $"lyra-html-editor-{Guid.NewGuid():N}";
    private readonly HtmlEditorPanels _panels = new();
    private HtmlEditorPanelActions? _panelActions;
    private HtmlEditorExtensionDispatch? _extensionDispatch;
    private ElementReference _source;
    private ElementReference _surface;
    private ElementReference _linkInput;
    private HtmlEditorVisualSurface? _visual;
    private HtmlEditorProofreading? _proofreading;
    private HtmlEditorSourceFace? _sourceFace;
    private HtmlEditorContextMenu? _menu;
    private LyraHtmlEditorMode _mode;
    private bool _modeInitialized;
    private LyraHtmlEditorMode _modeParameter;
    private HtmlEditorExtensionSet _extensionSet = HtmlEditorExtensionSet.Empty;
    private LyraHtmlEditorSelection? _caret;
    private HtmlEditorFormatState _selection = HtmlEditorFormatState.Empty;
    private int _selectGeneration;
    private bool _showBlocks;
    private bool _disposed;
    // Set once the scripts are released: until then, what was typed before the removal still reaches the value.
    private bool _released;
    // Set while the editor is open and, once it locks, until the script handed over what was typed before the lock.
    private bool _takesInput;
    private readonly LateInput _late = new(markup: true);
    private HtmlEditorDownload? _download;
    private HtmlEditorToolbarFit? _toolbarFit;
    private ElementReference _toolbar;
    private readonly HtmlEditorCounts _counts = new();
    private string? _cleanValue;

    /// <summary>
    /// The check of <see cref="LyraMailTemplateEditor"/>, which follows the field its host bound: this editor is bound to that
    /// component alone, which tells nothing of the record. Null outside of it.
    /// </summary>
    [CascadingParameter]
    private LateInput? EnclosingLate { get; set; }

    private LateInput Late => EnclosingLate ?? _late;

    // The value last given by the host or to it: another one at the next parameters is a change made by the host.
    private string? _knownValue;

    [Inject]
    private IJSRuntime JSRuntime { get; set; } = default!;

    [Inject]
    private IServiceProvider Services { get; set; } = default!;

    private ILogger? _logger;

    /// <summary>The logger of the editor; a host that registered no logging gets a logger that writes nothing.</summary>
    internal ILogger Logger => _logger ??= Services.GetService<ILogger<LyraHtmlEditor>>() ?? (ILogger)NullLogger.Instance;

    /// <summary>
    /// The accessible name of the editor. In the source face it is the <c>aria-label</c> of the text area,
    /// written only when set, so that the <c>label</c> of an enclosing <see cref="LyraFormField"/> names
    /// it otherwise. The visual face is an editable <c>div</c>, which a <c>label for</c> cannot name: inside
    /// a <see cref="LyraFormField"/> whose <c>For</c> is <see cref="LyraInputBase{TValue}.Id"/>, it and
    /// the region around the toolbar are named by that field's label (<c>aria-labelledby</c>); elsewhere
    /// they fall back to the localized "HTML editor", or "word processor" when <see cref="Sheet"/> is set.
    /// </summary>
    [Parameter] public string? Label { get; set; }
    // The name of the visual face when neither its Label nor the host names it.
    private string DefaultLabel => Localize(Sheet ? "DocumentEditorLabel" : "HtmlEditorLabel");

    /// <summary>The label of the enclosing form field when it names this editor and no <see cref="Label"/> is set.</summary>
    private string? VisualLabelledBy => string.IsNullOrWhiteSpace(Label) ? FormFieldLabelId : null;

    /// <summary>
    /// The <c>aria-label</c> of the visual face and its regions: none when a form field label names them,
    /// else the Label, else the host's own <c>aria-label</c>, else the default name.
    /// </summary>
    private string? VisualAriaLabel => VisualLabelledBy is null ? LyraAriaLabel.Of(Label, AdditionalAttributes) ?? DefaultLabel : null;

    /// <summary>
    /// Presents the visual face as a word processor: a sheet of paper centred on a muted background,
    /// with the toolbar sticking to the top while the page scrolls. Off by default. Pair it with
    /// <see cref="LyraHtmlEditorCommands.Document"/> as <see cref="Commands"/> and
    /// <see cref="ShowStatusBar"/> for a complete light word processor.
    /// </summary>
    [Parameter] public bool Sheet { get; set; }

    /// <summary>
    /// Shows a status bar under the editor: the word and character counts of the value (spaces
    /// included), and two buttons that download it as a standalone HTML file and as plain text. Off
    /// by default.
    /// </summary>
    [Parameter] public bool ShowStatusBar { get; set; }

    /// <summary>The name of the files the status bar downloads, without extension.</summary>
    [Parameter] public string FileName { get; set; } = "document";

    /// <summary>
    /// The title of the exported HTML file (<see cref="ExportHtmlAsync"/>). Null uses the first
    /// level-one heading of the value, then the localized "Document".
    /// </summary>
    [Parameter] public string? DocumentTitle { get; set; }

    /// <summary>The number of words of the current value.</summary>
    public int WordCount => Statistics.Words;

    /// <summary>The number of characters of the current value, spaces included.</summary>
    public int CharacterCount => Statistics.Characters;

    /// <summary>Whether the editor is framed as a document: the sheet, the status bar, or both.</summary>
    private bool Framed => Sheet || ShowStatusBar;

    // Class goes on the outermost element: the document frame when there is one, the editor otherwise.
    private string FrameClass => CssClassBuilder.Combine(["lyra-document-editor", Sheet ? "lyra-document-editor--sheet" : null, Class]);

    private string EditorClass => CssClassBuilder.Combine([
        "lyra-html-editor",
        _mode == LyraHtmlEditorMode.Visual ? "lyra-html-editor--visual" : "lyra-html-editor--source",
        _showBlocks && _mode == LyraHtmlEditorMode.Visual ? "lyra-html-editor--show-blocks" : null,
        Disabled ? "lyra-html-editor--disabled" : null,
        ReadOnly && !Disabled ? "lyra-html-editor--readonly" : null,
        CssClass,
        Framed ? null : Class]);

    /// <summary>The counts of the value, computed again only when it changes.</summary>
    private (int Words, int Characters) Statistics => _counts.Of(CurrentValue, EffectivePolicy, IsKnownClean(CurrentValue));

    /// <summary>The height of the source textarea in rows, and the minimum height of the visual surface.</summary>
    [Parameter] public int Rows { get; set; } = 12;

    /// <summary>
    /// Whether the editor is disabled: nothing can be typed or run, the toolbar is disabled, the source
    /// text area is disabled and the whole editor is dimmed.
    /// </summary>
    [Parameter] public bool Disabled { get; set; }

    /// <summary>
    /// Whether the value can be read, selected and copied but not changed: nothing can be typed, the
    /// toolbar is disabled, the visual surface is announced read-only (<c>aria-readonly</c>) and the
    /// source text area is <c>readonly</c>; the editor keeps its focus and is not dimmed. Inline elements
    /// still act when clicked. <see cref="Disabled"/> wins over it.
    /// </summary>
    [Parameter] public bool ReadOnly { get; set; }

    /// <summary>Whether the value is closed to editing, read-only or disabled.</summary>
    internal bool IsLocked => ReadOnly || Disabled;

    internal bool TakesInput => !IsLocked || _takesInput;

    /// <summary>Whether the script has mounted the visual surface (<c>data-lyra-ready</c>); editable only from then on.</summary>
    internal bool SurfaceReady => _visual is { SurfaceReady: true };

    /// <summary>Whether the editor was disposed, for the script imports that end after it left.</summary>
    internal bool IsDisposed => _disposed;

    /// <summary>Whether the source face shows a sanitised preview under the textarea. The visual face is its own preview.</summary>
    [Parameter] public bool ShowPreview { get; set; } = true;

    /// <summary>Identifiers of the elements that describe the editor, written as <c>aria-describedby</c> on the visual surface and the source text area; none when null.</summary>
    [Parameter] public string? AriaDescribedBy { get; set; }

    /// <summary>
    /// The toolbar, in order. Null uses <see cref="LyraHtmlEditorCommands.Default"/>; an application
    /// adds or reorders commands by passing its own list, typically built from that one.
    /// </summary>
    [Parameter] public IReadOnlyList<LyraHtmlEditorCommand>? Commands { get; set; }

    /// <summary>
    /// The most rows the toolbar takes: the buttons that would open a row beyond
    /// it move, from the end, into the "more" menu (⋮) at the end of the bar, and come back when the bar
    /// widens. Null, the default: the bar wraps onto as many rows as its commands need.
    /// </summary>
    [Parameter] public int? ToolbarRows { get; set; }

    /// <summary>
    /// Shows each command's name beside its icon while the toolbar is at least 64rem wide; narrower, the
    /// icons stand alone and the name stays in the tooltip. Off by default.
    /// </summary>
    [Parameter] public bool ToolbarLabels { get; set; }

    /// <summary>
    /// The special characters offered under the editing surface (the letters of the language being typed: the
    /// accented letters of French, the umlauts of German), one character or grapheme per item, drawn by a <see cref="LyraCharacterPalette"/>.
    /// A click types the character at the caret as one undo step, exactly like typing it. Shown on the visual
    /// face only, while the editor is editable (neither <see cref="ReadOnly"/> nor <see cref="Disabled"/>) and
    /// the list is not empty. Null, the default: no palette.
    /// </summary>
    [Parameter] public IReadOnlyList<string>? Characters { get; set; }

    private bool ShowsCharacterPalette => Characters is { Count: > 0 } && !IsLocked && _mode == LyraHtmlEditorMode.Visual;

    /// <summary>The face shown. The editor's own source button changes it and raises <see cref="ModeChanged"/>.</summary>
    [Parameter] public LyraHtmlEditorMode Mode { get; set; }
    /// <summary>Raised with the new face when the editor's own source button switches it; not raised when the parent changes <see cref="Mode"/>.</summary>
    [Parameter] public EventCallback<LyraHtmlEditorMode> ModeChanged { get; set; }

    /// <summary>
    /// What applications add to this editor, in order: commands placed in the toolbar, markup kept by the
    /// sanitiser, shortcuts, inline elements that act when clicked, a context menu and table readers.
    /// A parent may pass a new list on every render: the extensions are compared by instance.
    /// </summary>
    [Parameter] public IReadOnlyList<LyraHtmlEditorExtension>? Extensions { get; set; }

    /// <summary>
    /// Elements, attributes and classes kept beyond the built-in allow-list, wherever the editor sanitises:
    /// the policies of the <see cref="Extensions"/> merged. Null keeps the built-in allow-list alone.
    /// </summary>
    private LyraHtmlSanitizerPolicy? EffectivePolicy => _extensionSet.Policy;

    /// <summary>
    /// Raised, a moment after the caret or the selection stops moving in the visual face, with the
    /// elements around it. Not raised in the source face, nor for a move that changes nothing.
    /// </summary>
    [Parameter] public EventCallback<LyraHtmlEditorSelection> SelectionChanged { get; set; }

    /// <summary>The last selection the visual face reported, or null before the first one.</summary>
    internal LyraHtmlEditorSelection? CurrentSelection => _caret;

    internal string CurrentHtml => CurrentValue ?? string.Empty;

    /// <summary>The value as it stands, null included, for the collaborators that compare it.</summary>
    internal string? EditorValue => CurrentValue;

    /// <summary>The extensions taken together, built again only when <see cref="Extensions"/> changes.</summary>
    internal HtmlEditorExtensionSet ExtensionSet => _extensionSet;

    /// <summary>The editable surface of the visual face.</summary>
    internal ElementReference SurfaceElement => _surface;

    /// <summary>The text area of the source face.</summary>
    internal ElementReference SourceElement => _source;

    /// <summary>
    /// Whether the surface reports where the selection is: only when someone listens, through
    /// <see cref="SelectionChanged"/> or a command whose <see cref="LyraHtmlEditorCommand.Pressed"/> or
    /// <see cref="LyraHtmlEditorCommand.Enabled"/> depends on it.
    /// </summary>
    internal bool TracksSelection => SelectionChanged.HasDelegate
        || _extensionSet.TracksSelection
        || ArrangedCommands.Any(command => command.Pressed is not null || command.Enabled is not null);

    /// <summary>The HTML sanitised with the allow-list and the extensions' policies.</summary>
    internal string Clean(string? html) => LyraHtmlSanitizer.Sanitize(html, EffectivePolicy);

    internal string CleanPaste(string? html, string? text) => LyraHtmlSanitizer.SanitizePaste(html, text, EffectivePolicy);

    /// <summary>The toolbar before the tidying of separators: the editor's own, arranged by each extension.</summary>
    internal IReadOnlyList<LyraHtmlEditorCommand> ArrangedCommands => _extensionSet.Arrange(Commands ?? LyraHtmlEditorCommands.Default);
    internal LyraHtmlEditorMode CurrentMode => _mode;
    internal string SurfaceId => Id ?? _generatedId;
    private string LinkInputId => SurfaceId + "-link";

    /// <summary>The visual face, created on first use once the script runtime is injected.</summary>
    internal HtmlEditorVisualSurface Visual => _visual ??= new(this, JSRuntime);

    /// <summary>The proofreaders of the extensions as the surface script and the context menu use them.</summary>
    internal HtmlEditorProofreading Proofreading => _proofreading ??= new(this);

    internal void CancelProofreadingSuggestions() => Proofreading.Cancel();

    /// <summary>The source face, created on first use once the script runtime is injected.</summary>
    internal HtmlEditorSourceFace SourceFace => _sourceFace ??= new(this, JSRuntime, nameof(Value));

    private HtmlEditorDownload Download => _download ??= new(JSRuntime, () => _disposed);

    private HtmlEditorExtensionDispatch ExtensionDispatch => _extensionDispatch ??= new(this);

    private HtmlEditorPanelActions PanelActions => _panelActions ??= new(this, _panels, () => Visual, () => SourceFace);

    /// <summary>Opens the link field (the link shortcut of the surface script); nothing while locked.</summary>
    internal Task OpenLinkAsync() => PanelActions.OpenLinkAsync();

    /// <summary>The toolbar cut at its separators into groups of commands (see <see cref="HtmlEditorToolbar.Groups"/>), the commands placed in the menu left out.</summary>
    private List<List<LyraHtmlEditorCommand>> ToolbarGroups => HtmlEditorToolbar.Groups(ArrangedCommands.Where(command => !HtmlEditorToolbar.InMenu(command)).ToList());

    /// <summary>The script's view of the toolbar: its tooltips and, under a row limit, what moves to the menu.</summary>
    private HtmlEditorToolbarFit ToolbarFit => _toolbarFit ??= new(this, JSRuntime);

    /// <summary>The commands of the "more" menu, in toolbar order: those placed there, then those the row limit moved.</summary>
    private IReadOnlyList<LyraHtmlEditorCommand> MenuCommands => ArrangedCommands
        .Where(command => command.Action != LyraHtmlEditorAction.Separator
            && (HtmlEditorToolbar.InMenu(command) || (_toolbarFit?.Overflowed.Contains(command.Name) ?? false)))
        .ToList();

    /// <summary>Whether the bar ends with the "more" menu: a row limit, or a command placed in the menu.</summary>
    private bool ShowsMoreMenu => ToolbarRows is not null || ArrangedCommands.Any(HtmlEditorToolbar.InMenu);

    /// <summary>The package tooltip of a toolbar control: its name, then the command's description on the next line.</summary>
    private string TipOf(LyraHtmlEditorCommand command) =>
        string.IsNullOrWhiteSpace(command.Description) ? LabelOf(command) : LabelOf(command) + "\n" + command.Description;

    /// <summary>
    /// Rebuilds the extension set when <see cref="Extensions"/> holds other instances, then checks the
    /// merged sanitiser policy, that every custom command has a <see cref="LyraHtmlEditorCommand.Execute"/>
    /// handler and that every shortcut names a command the editor holds.
    /// </summary>
    /// <exception cref="InvalidOperationException">A custom command has no handler, or a shortcut names an unknown command.</exception>
    protected override void OnParametersSet()
    {
        base.OnParametersSet();
        if (EnclosingLate is null && _late.Follow(ValueExpression, CurrentValue))
        {
            ForgetHistory();
        }

        if (_modeInitialized && !LateInput.SameText(CurrentValue, _knownValue))
        {
            SourceFace.Follow(Late.Replace(CurrentValue));
        }

        _knownValue = CurrentValue;

        if (!_extensionSet.Matches(Extensions))
        {
            var extensionSet = HtmlEditorExtensionSet.For(Extensions);
            if (extensionSet.DuplicateShortcut is { } duplicate)
            {
                throw new InvalidOperationException($"The shortcut '{duplicate}' of {nameof(LyraHtmlEditor)} is declared twice.");
            }

            _extensionSet = extensionSet;
            _cleanValue = null;
        }

        LyraHtmlSanitizer.Validate(EffectivePolicy);
        _extensionSet.RequireComplete(ArrangedCommands, nameof(LyraHtmlEditor));
    }

    /// <summary>
    /// Takes the first <see cref="Mode"/> as the face shown, then switches face whenever the parent
    /// changes it, without raising <see cref="ModeChanged"/>.
    /// </summary>
    /// <returns>A task that completes once the face is switched.</returns>
    protected override async Task OnParametersSetAsync()
    {
        if (!_modeInitialized)
        {
            _modeInitialized = true;
            _modeParameter = Mode;
            _mode = Mode;
            return;
        }

        if (_modeParameter != Mode)
        {
            _modeParameter = Mode;
            await SwitchModeAsync(Mode, notify: false);
        }
    }

    /// <summary>
    /// On the visual face, mounts the editing surface with the sanitised value, or pushes a changed value
    /// or changed options to it; then focuses the link field when asked and brings the context menu script
    /// in line with the menu's open state (placed at the pointer).
    /// </summary>
    /// <param name="firstRender">True on the first render of the component.</param>
    /// <returns>A task that completes once the surface is up to date.</returns>
    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (_disposed)
        {
            return;
        }

        // A lost circuit, or a removal meanwhile, ends the call here: the surface is gone.
        _ = await ScriptCall.RunAsync(SyncScriptsAsync, () => _disposed);
    }

    private async Task SyncScriptsAsync()
    {
        await (_mode == LyraHtmlEditorMode.Visual ? Visual.SyncAsync() : SourceFace.SyncAsync());
        if (_disposed)
        {
            return;
        }

        await CompleteLockAsync();
        await ToolbarFit.SyncAsync(_toolbar, ToolbarRows);

        if (_panels.FocusLink)
        {
            _panels.FocusLink = false;
            await _linkInput.FocusAsync();
        }

        if (_menu is not null)
        {
            await _menu.SyncAsync();
        }
    }

    // The page is locked by this render: what was typed before is taken in, then nothing more until the editor opens again.
    private async Task CompleteLockAsync()
    {
        if (IsLocked && _takesInput)
        {
            var before = CurrentValue;
            await CaptureVisualAsync();
            if (!string.Equals(before, CurrentValue, StringComparison.Ordinal))
            {
                StateHasChanged();
            }
        }

        _takesInput = !IsLocked;
    }

    internal Task DispatchAsync(Func<Task> work) => LyraGuardedDispatch.RunAsync(InvokeAsync, () => _disposed, StateHasChanged, work);

    internal Task DispatchAsync(Action work) => DispatchAsync(LyraGuardedDispatch.Synchronous(work));

    /// <summary>Renders the editor again, from any thread.</summary>
    internal Task RenderAsync() => InvokeAsync(StateHasChanged);

    /// <summary>Renders the editor again, already on the dispatcher.</summary>
    internal void Rerender() => StateHasChanged();

    internal Task HandleVisualInputAsync(string html) =>
        LyraGuardedDispatch.RunAsync(InvokeAsync, () => _released, StateHasChanged, () => Visual.TakeInputAsync(html));

    internal void HandleVisualState(string state) => _selection = HtmlEditorFormatState.Parse(state);

    internal async Task HandleSelectionAsync(string json)
    {
        if (_mode != LyraHtmlEditorMode.Visual)
        {
            return;
        }

        _caret = LyraHtmlEditorSelection.Parse(json);
        await SelectionChanged.InvokeAsync(_caret);
        await _extensionSet.NotifySelectionAsync(_caret);
    }

    // shown: the text the page showed in the text area as this was typed (HtmlEditorSourceFace.Shown).
    internal Task HandleSourceInputAsync(int shown, string? text) => SourceFace.TakeInputAsync(shown, text);

    internal async Task RunAsync(LyraHtmlEditorCommand command)
    {
        if (IsDisabled(command))
        {
            return;
        }

        if (command.Action == LyraHtmlEditorAction.Custom)
        {
            await CaptureVisualAsync();
            await command.Execute!(new LyraHtmlEditorCommandContext(this));
            return;
        }

        await RunBuiltInAsync(command.Action, null);
    }

    private Task ChooseAsync(LyraHtmlEditorCommand command, ChangeEventArgs args)
    {
        _selectGeneration++;
        return RunBuiltInAsync(command.Action, args.Value?.ToString());
    }

    internal async Task RunBuiltInAsync(LyraHtmlEditorAction action, string? argument)
    {
        if (IsLocked)
        {
            return;
        }

        // The link field already checked its address; one handed over by a command (ExecuteAsync) is checked
        // here, so a script address never reaches the surface, where the sanitised value would not redraw it.
        if (action == LyraHtmlEditorAction.Link && !string.IsNullOrWhiteSpace(argument))
        {
            argument = LyraUriPolicy.EnsureSafe(argument, nameof(LyraHtmlEditorAction.Link));
        }

        if (EditorAction(action, argument) is { } handled)
        {
            await handled;
        }
        else if (_mode == LyraHtmlEditorMode.Visual)
        {
            await Visual.ExecuteAsync(HtmlEditorToolbar.ScriptName(action), argument);
        }
        else
        {
            await SourceFace.ExecuteAsync(action, argument);
        }
    }

    /// <summary>
    /// The work of an action the editor does itself (history, faces, panels, the link field), or null
    /// for an action the face writes into the document.
    /// </summary>
    private Task? EditorAction(LyraHtmlEditorAction action, string? argument) => action switch
    {
        LyraHtmlEditorAction.Custom or LyraHtmlEditorAction.Separator => Task.CompletedTask,
        LyraHtmlEditorAction.Undo => UndoAsync(),
        LyraHtmlEditorAction.Redo => RedoAsync(),
        LyraHtmlEditorAction.ToggleSource =>
            SwitchModeAsync(_mode == LyraHtmlEditorMode.Visual ? LyraHtmlEditorMode.Source : LyraHtmlEditorMode.Visual, notify: true),
        LyraHtmlEditorAction.Link when argument is null => PanelActions.OpenLinkAsync(),
        LyraHtmlEditorAction.ShowBlocks => ToggleBlocks(),
        LyraHtmlEditorAction.ChangeCase when argument is not ("upper" or "lower" or "title") => Task.CompletedTask,
        LyraHtmlEditorAction.InsertSpecialCharacter when string.IsNullOrEmpty(argument) => PanelActions.OpenPanel(HtmlEditorPanel.Characters),
        LyraHtmlEditorAction.InsertSpecialCharacter => PanelActions.InsertCharacterAsync(argument!),
        LyraHtmlEditorAction.ImportTable => PanelActions.OpenPanel(HtmlEditorPanel.Table),
        _ => null
    };

    private Task ToggleBlocks()
    {
        _showBlocks = !_showBlocks;
        return Task.CompletedTask;
    }

    internal async Task InsertHtmlAsync(string html)
    {
        if (IsLocked || string.IsNullOrEmpty(html))
        {
            return;
        }

        var clean = Clean(html);
        if (_mode == LyraHtmlEditorMode.Visual)
        {
            await Visual.ExecuteAsync("inserthtml", clean);
        }
        else
        {
            await SourceFace.WrapSelectionAsync(clean, string.Empty);
        }
    }

    internal async Task ReplaceHtmlAsync(string html)
    {
        if (IsLocked)
        {
            return;
        }

        await CaptureVisualAsync();
        var clean = Clean(html);
        if (string.Equals(CurrentValue, clean, StringComparison.Ordinal))
        {
            await CommitAsync(clean);
            return;
        }

        // The whole value, given by the host: it owes nothing to what is on screen.
        await ReaderEditAsync(() => TakeAsync(clean));
    }

    // A value written here but the reader's doing: the script of the face shown announces it as unsaved input, the
    // visual one with the value pushed to its surface, the source one once its text area holds it.
    private async Task ReaderEditAsync(Func<Task> change)
    {
        var source = _mode == LyraHtmlEditorMode.Source;
        if (!source)
        {
            Visual.MarkReaderEdit();
        }

        await change();
        if (source)
        {
            await SourceFace.AnnounceEditAsync();
        }
    }

    /// <summary>
    /// Takes a sanitised value as the new one, recorded as one undo step when it differs. Once the editor is removed, it is
    /// taken only with the proof that the bound field still belongs to the record it was typed in.
    /// </summary>
    /// <param name="value">The sanitised value.</param>
    /// <param name="sent">The same as the script sent it; null when it comes from no script.</param>
    internal async Task CommitAsync(string value, string? sent = null)
    {
        _cleanValue = value;
        if (string.Equals(CurrentValue, value, StringComparison.Ordinal))
        {
            Late.Seen(sent ?? value);
        }
        else if (Late.Takes(_disposed, FieldIdentifier.FieldName, Logger))
        {
            await TakeAsync(value, sent);
        }
    }

    private async Task TakeAsync(string value, string? sent = null)
    {
        _cleanValue = value;
        _undo.Push(CurrentValue ?? string.Empty);
        _redo.Clear();
        if (_disposed)
        {
            await Late.HandOverAsync(Logger, value, () => SetCurrentValueAsync(value));
        }
        else
        {
            _knownValue = value;
            Late.Give(value, () => CurrentValue = value, sent);
        }
    }

    /// <summary>The value comes from another record: undoing would write the text of the former one in it.</summary>
    internal void ForgetHistory()
    {
        _undo.Clear();
        _redo.Clear();
    }

    internal async Task UndoAsync()
    {
        if (IsLocked)
        {
            return;
        }

        await CaptureVisualAsync();
        if (_undo.TryPop(out var previous))
        {
            await ReaderEditAsync(() =>
            {
                _redo.Push(CurrentValue ?? string.Empty);
                Late.Give(previous, () => CurrentValue = previous);
                return Task.CompletedTask;
            });
        }
    }

    internal async Task RedoAsync()
    {
        if (IsLocked)
        {
            return;
        }

        await CaptureVisualAsync();
        if (_redo.TryPop(out var next))
        {
            await ReaderEditAsync(() =>
            {
                _undo.Push(CurrentValue ?? string.Empty);
                Late.Give(next, () => CurrentValue = next);
                return Task.CompletedTask;
            });
        }
    }

    /// <summary>
    /// Takes in what was typed in the visual surface and not yet reported, so a command, the history
    /// or a mode switch never acts on a value a quarter of a second old.
    /// </summary>
    internal Task CaptureVisualAsync() => Task.WhenAll(SourceFace.FlushInputAsync(), _visual is null ? Task.CompletedTask : _visual.CaptureAsync());

    /// <summary>
    /// Takes in a surface the host changed through its own script, outside a command (a click on
    /// an inline note, an accepted suggestion): the document is read, sanitised with the allow-list
    /// and the extensions' policies, committed as one undo step and raised through
    /// <c>ValueChanged</c> when it differs. What the sanitiser removed is also removed from the
    /// surface. It also takes in at once what the reader typed and the editor has not reported yet, in
    /// both faces: a host that saves or navigates by code awaits it first. What was typed before
    /// the editor was disabled or made read-only is taken in too. Does nothing once such a lock is complete (the
    /// value then holds everything typed), before the surface is mounted, or once the editor is removed.
    /// Safe to call from any thread: the work runs on the renderer's dispatcher.
    /// </summary>
    public Task CommitDomAsync() => InvokeAsync(async () =>
    {
        if (_disposed)
        {
            return;
        }

        await CommitSurfaceAsync();
        StateHasChanged();
    });

    /// <summary>The body of <see cref="CommitDomAsync"/>, already on the dispatcher (a command's context calls it).</summary>
    internal async Task CommitSurfaceAsync()
    {
        await SourceFace.FlushInputAsync();
        if (_visual is not null && !_disposed)
        {
            await _visual.CommitSurfaceAsync();
        }
    }

    /// <summary>The surface element of the visual face, or null in the source face.</summary>
    internal ElementReference? SurfaceReference => _mode == LyraHtmlEditorMode.Visual && _visual is { Mounted: true } ? _surface : null;

    /// <summary>The value, once what the visual surface still holds back has been taken in.</summary>
    internal async Task<string> CaptureAsync()
    {
        await CaptureVisualAsync();
        return CurrentHtml;
    }

    /// <summary>
    /// The value as a complete HTML file, what was typed a moment ago included: the <c>lang</c> of the
    /// current UI culture, the <see cref="DocumentTitle"/> (or the first level-one heading), and the
    /// editor's classes turned into declarations, so the file reads the same anywhere.
    /// </summary>
    public async Task<string> ExportHtmlAsync()
    {
        var html = await CaptureAsync();
        // Sanitised once with the editor's policy (the extensions' markup included), unless it already is.
        var clean = IsKnownClean(html) ? html : Clean(html);
        var title = DocumentTitle ?? LyraHtmlText.FirstHeading(clean, EffectivePolicy, isSanitized: true) ?? Localize("DocumentEditorDefaultTitle");
        return LyraHtmlText.ToStandaloneDocument(clean, title, CultureInfo.CurrentUICulture.Name, EffectivePolicy, isSanitized: true);
    }

    /// <summary>The value as plain text, what was typed a moment ago included.</summary>
    public async Task<string> ExportTextAsync()
    {
        var html = await CaptureAsync();
        return LyraHtmlText.ToPlainText(html, EffectivePolicy, IsKnownClean(html));
    }

    /// <summary>Whether the value is the one last committed, which was sanitised with the policy in force.</summary>
    private bool IsKnownClean(string? html) => html is not null && string.Equals(html, _cleanValue, StringComparison.Ordinal);

    private async Task DownloadHtmlAsync() =>
        await Download.RunAsync(FileName, ".html", "text/html;charset=utf-8", await ExportHtmlAsync());

    private async Task DownloadTextAsync() =>
        await Download.RunAsync(FileName, ".txt", "text/plain;charset=utf-8", await ExportTextAsync());

    internal Task<bool> ReplaceClosestAsync(string selector, string html) => Visual.ReplaceClosestAsync(selector, html);

    internal Task ReplaceActivatedAsync(string html) => Visual.ReplaceActivatedAsync(html);

    /// <summary>The first proposal of the extensions that suggest text, or null.</summary>
    internal Task<string?> SuggestAsync(string textBeforeCaret) => ExtensionDispatch.SuggestAsync(textBeforeCaret);

    /// <summary>Runs the command an extension shortcut names; only on the visual face.</summary>
    internal Task HandleShortcutAsync(int index) => ExtensionDispatch.HandleShortcutAsync(index);

    /// <summary>Hands the activation of an inline element to the extension that owns it; only on the visual face.</summary>
    internal Task HandleElementActivatedAsync(int index, string element, string text) => ExtensionDispatch.HandleElementActivatedAsync(index, element, text);

    internal Task SetActivatedTextAsync(string text) => Visual.SetActivatedTextAsync(text);

    internal Task<LyraHtmlCaretSplit> GetHtmlAroundCaretAsync() => Visual.GetHtmlAroundCaretAsync();

    internal Task<string> GetSelectedTextAsync() => Visual.GetSelectedTextAsync();

    internal Task InsertTextAsync(string text) => Visual.InsertTextAsync(text);

    // ── The contracts its contexts (IHtmlEditorDocument) and collaborators (IHtmlEditorHost) reach the editor through ──

    string IHtmlEditorDocument.CurrentHtml => CurrentHtml;
    LyraHtmlEditorMode IHtmlEditorDocument.CurrentMode => CurrentMode;
    LyraHtmlEditorSelection? IHtmlEditorDocument.CurrentSelection => CurrentSelection;
    ElementReference? IHtmlEditorDocument.SurfaceReference => SurfaceReference;
    Task IHtmlEditorDocument.CommitSurfaceAsync() => CommitSurfaceAsync();
    Task IHtmlEditorDocument.InsertHtmlAsync(string html) => InsertHtmlAsync(html);
    Task IHtmlEditorDocument.ReplaceHtmlAsync(string html) => ReplaceHtmlAsync(html);
    Task IHtmlEditorDocument.RunBuiltInAsync(LyraHtmlEditorAction action, string? argument) => RunBuiltInAsync(action, argument);
    Task<bool> IHtmlEditorDocument.ReplaceClosestAsync(string selector, string html) => ReplaceClosestAsync(selector, html);
    Task<LyraHtmlCaretSplit> IHtmlEditorDocument.GetHtmlAroundCaretAsync() => GetHtmlAroundCaretAsync();
    Task<string> IHtmlEditorDocument.GetSelectedTextAsync() => GetSelectedTextAsync();
    Task IHtmlEditorDocument.InsertTextAsync(string text) => InsertTextAsync(text);
    Task IHtmlEditorDocument.ReplaceActivatedAsync(string html) => ReplaceActivatedAsync(html);
    Task IHtmlEditorDocument.SetActivatedTextAsync(string text) => SetActivatedTextAsync(text);
    bool IHtmlEditorHost.IsLocked => IsLocked;
    bool IHtmlEditorHost.TakesInput => TakesInput;
    bool IHtmlEditorHost.IsDisposed => IsDisposed;
    bool IHtmlEditorHost.TracksSelection => TracksSelection;
    string? IHtmlEditorHost.EditorValue => EditorValue;
    HtmlEditorExtensionSet IHtmlEditorHost.ExtensionSet => ExtensionSet;
    ElementReference IHtmlEditorHost.SurfaceElement => SurfaceElement;
    ElementReference IHtmlEditorHost.SourceElement => SourceElement;
    string IHtmlEditorHost.SurfaceId => SurfaceId;
    LateInput IHtmlEditorHost.Late => Late;
    ILogger IHtmlEditorHost.Logger => Logger;
    IReadOnlyList<LyraHtmlEditorCommand> IHtmlEditorHost.ArrangedCommands => ArrangedCommands;
    string IHtmlEditorHost.Clean(string? html) => Clean(html);
    string IHtmlEditorHost.CleanPaste(string? html, string? text) => CleanPaste(html, text);
    Task IHtmlEditorHost.CommitAsync(string value, string? sent) => CommitAsync(value, sent);
    void IHtmlEditorHost.Rerender() => Rerender();
    Task IHtmlEditorHost.RenderAsync() => RenderAsync();
    Task IHtmlEditorHost.DispatchAsync(Func<Task> work) => DispatchAsync(work);
    Task IHtmlEditorHost.DispatchAsync(Action work) => DispatchAsync(work);
    Task IHtmlEditorHost.RunAsync(LyraHtmlEditorCommand command) => RunAsync(command);
    Task IHtmlEditorHost.CaptureVisualAsync() => CaptureVisualAsync();
    void IHtmlEditorHost.CancelProofreadingSuggestions() => CancelProofreadingSuggestions();
    Task IHtmlEditorHost.HandleVisualInputAsync(string html) => HandleVisualInputAsync(html);
    void IHtmlEditorHost.HandleVisualState(string state) => HandleVisualState(state);
    Task IHtmlEditorHost.HandleSelectionAsync(string json) => HandleSelectionAsync(json);
    Task IHtmlEditorHost.UndoAsync() => UndoAsync();
    Task IHtmlEditorHost.RedoAsync() => RedoAsync();
    Task IHtmlEditorHost.OpenLinkAsync() => OpenLinkAsync();
    Task IHtmlEditorHost.HandleShortcutAsync(int index) => HandleShortcutAsync(index);
    Task IHtmlEditorHost.HandleElementActivatedAsync(int index, string element, string text) => HandleElementActivatedAsync(index, element, text);
    Task IHtmlEditorHost.HandleContextMenuAsync(double x, double y, string? selection, string? issue) => HandleContextMenuAsync(x, y, selection, issue);
    Task<string?> IHtmlEditorHost.SuggestAsync(string textBeforeCaret) => SuggestAsync(textBeforeCaret);
    Task<string?> IHtmlEditorHost.ProofreadAsync(string[] texts, string?[] languages) => Proofreading.CheckAsync(texts, languages);

    // ── Panels of the built-in special characters and table import (HtmlEditorPanels) ──

    private IEnumerable<int> VisibleCharacters => _panels.VisibleCharacters(key => Localize(key));

    // ── Context menu (HtmlEditorContextMenu): opened at the pointer over the surface and drawn in place ──

    private HtmlEditorContextMenu Menu => _menu ??= new(this, JSRuntime, () => Localize("HtmlEditorContextMenu"));

    private bool IsMenuOpen => _menu is { IsOpen: true };

    /// <summary>The <c>role="menu"</c> list around the given rows, drawn by the shared engine.</summary>
    private RenderFragment<RenderFragment> ContextMenuList => Menu.List;

    /// <summary>
    /// Opens the context menu: on a passage a proofreader flagged, its corrections and actions come first and are asked
    /// for once the menu shows; elsewhere, the extensions' entries alone, and no menu when they have none.
    /// </summary>
    internal async Task HandleContextMenuAsync(double x, double y, string? selection, string? issue = null)
    {
        var flagged = _mode == LyraHtmlEditorMode.Visual && Proofreading.Begin(issue);
        if ((_extensionSet.ContextMenu.Count == 0 && !flagged) || _mode != LyraHtmlEditorMode.Visual)
        {
            return;
        }

        if (selection is not null)
        {
            _caret = LyraHtmlEditorSelection.Parse(selection);
        }

        await Menu.OpenAsync(x, y);
        if (flagged)
        {
            await Proofreading.LoadSuggestionsAsync();
            // The corrections came after the menu was placed with one row: placed again, it stays in the window.
            Menu.Replace();
        }
    }

    // The entries of a flagged passage: the item has closed the menu and given the focus back to the surface.
    private async Task ApplyCorrectionAsync(string text)
    {
        Proofreading.Forget();
        await Visual.ProofreadReplaceAsync(text);
    }

    private async Task IgnoreIssueAsync()
    {
        Proofreading.Forget();
        await Visual.ProofreadIgnoreAsync();
    }

    private async Task RecordIssueAsync(bool dictionary)
    {
        await Proofreading.RecordAsync(dictionary);
        await Visual.ProofreadRecheckAsync();
    }

    /// <summary>Closes the context menu; the focus goes back to the surface with <paramref name="restoreFocus"/>.</summary>
    internal Task CloseMenuAsync(bool restoreFocus) => _menu is null ? Task.CompletedTask : _menu.CloseAsync(restoreFocus);

    /// <summary>
    /// Runs an entry of the context menu where the menu was opened. The item has already closed the menu
    /// and given the focus back to the surface; the selection the menu opened on is put back first.
    /// </summary>
    private async Task RunFromMenuAsync(LyraHtmlEditorCommand command)
    {
        if (_visual is not null)
        {
            await _visual.RestoreMenuSelectionAsync();
        }

        await RunAsync(command);
    }

    private async Task SwitchModeAsync(LyraHtmlEditorMode target, bool notify)
    {
        if (_mode == target)
        {
            return;
        }

        await SourceFace.FlushInputAsync();

        if (_mode == LyraHtmlEditorMode.Visual)
        {
            // The context menu belongs to the visual surface: it must not come back with it.
            await CloseMenuAsync(restoreFocus: false);
            await CaptureVisualAsync();
            if (_visual is not null)
            {
                await _visual.UnmountAsync();
            }
        }

        _mode = target;
        _selection = HtmlEditorFormatState.Empty;
        _caret = null;
        _panels.HideLink();
        // The parameter is only followed when the parent changes it: a parent that re-renders
        // without binding Mode must not switch the face back.
        if (notify)
        {
            await ModeChanged.InvokeAsync(target);
        }
    }

    private bool IsDisabled(LyraHtmlEditorCommand command) =>
        HtmlEditorToolbar.IsDisabled(command, IsLocked, _mode, _caret, _selection, _undo.Count > 0, _redo.Count > 0);

    private string LabelOf(LyraHtmlEditorCommand command) =>
        !string.IsNullOrWhiteSpace(command.Label) ? command.Label! : Localize(HtmlEditorToolbar.LabelKey(command.Action));

    private static LyraIconName? IconOf(LyraHtmlEditorCommand command) => HtmlEditorToolbar.IconOf(command);

    /// <summary>The pressed state of a toggle, from the formatting at the caret; null for a plain action.</summary>
    private string? PressedOf(LyraHtmlEditorCommand command) => HtmlEditorToolbar.PressedOf(command, _mode, _caret, _selection, _showBlocks);

    /// <summary>Takes the text as the value once sanitised with the editor's policy; parsing never fails.</summary>
    /// <param name="value">The HTML to parse.</param>
    /// <param name="result">The sanitised HTML.</param>
    /// <param name="validationErrorMessage">Always null.</param>
    /// <returns>Always true.</returns>
    protected override bool TryParseValueFromString(string? value, out string result, out string validationErrorMessage)
    {
        result = Clean(value);
        validationErrorMessage = null!;
        return true;
    }

    /// <summary>
    /// Hands what was typed and not reported yet to the bound value, then releases the form subscription,
    /// the visual surface, a context menu still open, the script modules and the script's reference to the
    /// component; a lost circuit is ignored.
    /// </summary>
    /// <remarks>
    /// The text comes from the page, so <c>ValueChanged</c> is raised after the removal, and never when nothing was
    /// pending. A parent removed as well still gets it: its callback runs and its render request is ignored. A failure of
    /// the host never ends the page nor stops the releases: an exception of <c>ValueChanged</c> or of an
    /// <see cref="EditContext.OnFieldChanged"/> handler is then logged as an error. The text is handed
    /// over only when the bound field still belongs to the record it was typed in; it is dropped with a warning when the
    /// field is a member of a component, is read from another object by then, was changed since, or has another editor.
    /// </remarks>
    /// <returns>A task that completes once everything is released.</returns>
    public async ValueTask DisposeAsync()
    {
        // One limit for the whole disposal, not for each release: the text a slow page gives after it still reaches the host.
        _ = await ScriptCall.WithinLimitAsync(DisposeScriptsAsync);
        GC.SuppressFinalize(this);
    }

    private async Task DisposeScriptsAsync()
    {
        _disposed = true;
        // Blazor calls only DisposeAsync on a component that has both: the form subscription of
        // InputBase is released through its own Dispose.
        ((IDisposable)this).Dispose();
        try
        {
            // Both at once, so neither face waits for the other to ask the page for what it still holds.
            await Task.WhenAll(
                _sourceFace is null ? Task.CompletedTask : InvokeAsync(_sourceFace.ReleaseAsync),
                _visual is null ? Task.CompletedTask : _visual.DisposeAsync().AsTask());
        }
        finally
        {
            _released = true;
            await ReleaseToolsAsync();
        }
    }

    // What stands around the faces, released whatever their own release came to.
    private async Task ReleaseToolsAsync()
    {
        _proofreading?.Dispose();
        // A menu still open, the row limit of the toolbar with this editor's share of the tooltips, and the download script;
        // a lost circuit is ignored by each of them.
        foreach (var tool in new IAsyncDisposable?[] { _menu, _toolbarFit, _download })
        {
            if (tool is not null)
            {
                await tool.DisposeAsync();
            }
        }
    }
}

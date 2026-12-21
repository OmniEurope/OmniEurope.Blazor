using System.Text.RegularExpressions;

namespace LyraEuropa.Blazor.Components;

/// <summary>
/// A minimal structured editor for a document the host converted to <see cref="LyraDocument"/>: the text of its runs is
/// edited in place, its fields are filled in with the input that matches their kind, and a paragraph may carry a drawing.
/// It reports what changed as an <see cref="LyraDocumentChangeSet"/>; it has no formatting toolbar and no paragraph editing.
/// </summary>
/// <remarks>
/// <para>
/// The component knows no document format, and the package references no document library: the host maps its document to
/// <see cref="LyraDocument"/> and applies the change set back. The editor never changes the document it was given.
/// </para>
/// <para>
/// A run is edited as plain text on one line: Enter makes no paragraph, and a paste or a drop is inserted as plain text with
/// its line breaks turned into spaces (<c>lyra-structured-document.js</c> does this, and reads the text back on every input
/// and when the run loses the focus). The run is drawn with the CSS class <see cref="StyleClasses"/> gives for its
/// <see cref="LyraDocumentRun.StyleKey"/>, which is rendering only.
/// </para>
/// <para>
/// A field is a chip with its label and its value; clicking it or pressing Enter or Space on it opens a popover with the
/// input of its kind: <see cref="LyraDatePicker"/> for a date, <see cref="LyraNumeric{TValue}"/> for a number,
/// <see cref="LyraDropDown{TValue}"/> over the items for a list, <see cref="LyraAutocomplete{TValue}"/> over the items when
/// the list allows free text, <see cref="LyraTextBox"/> for text. A choice applies as soon as it is made (a text or number as it
/// is typed) and the popover stays open; Escape or a click outside closes it, Escape giving the focus back to the chip.
/// </para>
/// <para>
/// With <see cref="AllowDrawings"/> each paragraph has an "Insert a drawing" (then "Replace the drawing") button that opens a
/// dialog around an <see cref="LyraInkCanvas"/> shaped like the paragraph's drawing sheet (400 by 150 points for a new
/// one); validating stores the strokes and a transparent PNG in the change set and draws the strokes under the paragraph,
/// as an inline SVG, so no <c>data:</c> address is involved. The paragraph shows each stroke as one line of its width:
/// the pen pressure shapes only the PNG. <see cref="ReadOnly"/> turns all editing off.
/// </para>
/// <para>
/// <see cref="Culture"/> formats the date and number a field chip shows, and is handed to the <see cref="LyraDatePicker"/> and the
/// <see cref="LyraNumeric{TValue}"/> a chip opens: the date is written and read, and the calendar named, in that culture, and a number
/// typed with a comma is read in it. Null, the default, is the culture of the page for all of them.
/// </para>
/// </remarks>
public partial class LyraDocumentEditor : IAsyncDisposable
{
    private const double DefaultDrawingWidthPt = 400;
    private const double DefaultDrawingHeightPt = 150;
    private const string ModulePath = LyraModules.StructuredDocument;

    private static readonly Regex LineBreaks = new(@"\s*[\r\n]+\s*", RegexOptions.CultureInvariant, TimeSpan.FromSeconds(1));

    private readonly string _generatedId = $"lyra-document-editor-{Guid.NewGuid():N}";
    private readonly Dictionary<string, string> _runEdits = new(StringComparer.Ordinal);
    private readonly Dictionary<string, string?> _fieldEdits = new(StringComparer.Ordinal);
    private readonly Dictionary<string, (LyraDocumentDrawing Drawing, byte[] Png)> _drawingEdits = new(StringComparer.Ordinal);
    private ElementReference _root;
    private Task<IJSObjectReference?>? _moduleTask;
    private DotNetObjectReference<StructuredDocumentInteropBridge>? _bridge;
    private DocumentEditorIndex _index = default!;
    private LyraDocument? _readDocument;
    private int _generation;
    private bool _plainTextOnly = true;
    private bool _disposed;
    private LyraDocumentBlock? _draftBlock;
    private IReadOnlyList<LyraInkStroke> _draft = [];
    private double _draftWidthPt = DefaultDrawingWidthPt;
    private double _draftHeightPt = DefaultDrawingHeightPt;
    private LyraInkCanvas? _draftCanvas;

    /// <summary>
    /// The document to edit. Required; never changed by the editor. The editor reads it again, and drops the changes it
    /// holds, when the parameter is given another instance, so give a new document to start from a new text and keep
    /// the same one to keep editing.
    /// </summary>
    /// <exception cref="ArgumentNullException">The document is null.</exception>
    /// <exception cref="ArgumentException">The document breaks a rule of the model: a missing or duplicate id, a value that does not fit its field's kind, a list without items that does not allow free text, an unknown inline, a drawing without a usable size.</exception>
    [Parameter, EditorRequired]
    public LyraDocument Document { get; set; } = default!;

    /// <summary>
    /// Raised after each edit (a keystroke in a run, a value chosen in a field, a drawing validated) with the change set
    /// accumulated since the <see cref="Document"/> the component last received. An edit that puts a run or a field back to
    /// what the document says is raised too, with a change set that no longer holds it.
    /// </summary>
    [Parameter]
    public EventCallback<LyraDocumentChangeSet> OnChange { get; set; }

    /// <summary>Whether all editing is off: the text cannot be typed in, the chips open nothing, the drawing buttons are gone. Off by default.</summary>
    [Parameter]
    public bool ReadOnly { get; set; }

    /// <summary>
    /// Gives the CSS class a run is drawn with, from its <see cref="LyraDocumentRun.StyleKey"/> (called only for a run that has
    /// one). A null or blank class adds nothing. Null, the default, draws every run alike. Rendering only: a change set never
    /// mentions a style.
    /// </summary>
    [Parameter]
    public Func<string, string?>? StyleClasses { get; set; }

    /// <summary>Whether each paragraph offers a drawing (the button, the dialog, the drawing shown under the paragraph). True by default; false still shows the drawings the document holds.</summary>
    [Parameter]
    public bool AllowDrawings { get; set; } = true;

    /// <summary>The culture the date and number of a field chip are written in. Null, the default, is the culture of the page.</summary>
    [Parameter]
    public CultureInfo? Culture { get; set; }

    /// <summary>The accessible name of the editor. Null, the default, is the localized "Document".</summary>
    [Parameter]
    public string? Label { get; set; }

    [Inject]
    private IJSRuntime JavaScript { get; set; } = default!;

    private string RootId => Id ?? _generatedId;

    private string EffectiveLabel => LocalizeOr(Label, "DocumentViewerLabel");

    private string? RunEditable => ReadOnly ? null : _plainTextOnly ? "plaintext-only" : "true";

    private CultureInfo Format => Culture ?? CultureInfo.CurrentCulture;

    private double DraftAspect => _draftWidthPt / _draftHeightPt;

    /// <summary>
    /// Reads the document again, and starts its changes over, when the host gave another instance; the new document is
    /// checked first, so one that breaks a rule leaves the editor as it was.
    /// </summary>
    /// <exception cref="ArgumentNullException"><see cref="Document"/> is null.</exception>
    /// <exception cref="ArgumentException">The document breaks a rule of the model.</exception>
    protected override void OnParametersSet()
    {
        base.OnParametersSet();
        ArgumentNullException.ThrowIfNull(Document);
        if (!ReferenceEquals(Document, _readDocument))
        {
            _index = DocumentEditorIndex.Build(Document, nameof(Document));
            _readDocument = Document;
            Discard();
        }
    }

    /// <summary>
    /// On the first render attaches the script that reads the runs back, and learns from it whether the browser edits a
    /// span as plain text (it draws the spans editable another way when it does not). A lost circuit is ignored.
    /// </summary>
    /// <param name="firstRender">True on the first render.</param>
    /// <returns>A task that completes when the script is attached.</returns>
    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (!firstRender)
        {
            return;
        }

        // A lost circuit ends the call here: the circuit is gone, and the editor with it.
        _ = await ScriptCall.RunAsync(async () =>
        {
            _moduleTask = LyraScriptModule.ImportAsync(JavaScript, ModulePath, () => _disposed);
            var module = await _moduleTask;
            if (module is null)
            {
                return;
            }

            _bridge = DotNetObjectReference.Create(new StructuredDocumentInteropBridge(HandleRunTextAsync));
            _plainTextOnly = await module.InvokeAsync<bool>("attach", _root, _bridge);
            if (!_plainTextOnly)
            {
                StateHasChanged();
            }
        });
    }

    /// <summary>Detaches and releases the editor script and its .NET reference.</summary>
    /// <returns>A task that completes when the script is released.</returns>
    public async ValueTask DisposeAsync()
    {
        _disposed = true;
        await LyraScriptModule.DetachAndReleaseAsync(_moduleTask, _root);

        _bridge?.Dispose();
        GC.SuppressFinalize(this);
    }

    /// <summary>
    /// What changed since the <see cref="Document"/> the component last received: the runs whose text differs, the fields whose
    /// value differs and the drawings made, each in the order of the document. A new object each time.
    /// </summary>
    /// <returns>The change set; empty (see <see cref="LyraDocumentChangeSet.IsEmpty"/>) when nothing was changed.</returns>
    public LyraDocumentChangeSet GetChangeSet()
    {
        List<LyraRunTextChange> runs = [];
        List<LyraFieldValueChange> fields = [];
        List<LyraDrawingChange> drawings = [];
        foreach (var block in Document.Blocks)
        {
            if (_drawingEdits.TryGetValue(block.Id, out var edit))
            {
                drawings.Add(new LyraDrawingChange(block.Id, edit.Drawing, edit.Png));
            }

            foreach (var inline in block.Inlines)
            {
                switch (inline)
                {
                    case LyraDocumentRun run when _runEdits.TryGetValue(run.Id, out var text):
                        runs.Add(new LyraRunTextChange(run.Id, text));
                        break;
                    case LyraDocumentField field when _fieldEdits.TryGetValue(field.Id, out var value):
                        fields.Add(new LyraFieldValueChange(field.Id, field.Tag, value));
                        break;
                }
            }
        }

        return new LyraDocumentChangeSet(runs, fields, drawings);
    }

    /// <summary>
    /// Drops every change: the runs, fields and drawings are drawn as the <see cref="Document"/> says again, and the next change
    /// set starts empty. <see cref="OnChange"/> is not raised. The host calls it once it has applied a change set to its own
    /// document without handing the editor a new <see cref="Document"/>.
    /// </summary>
    public void ResetChanges()
    {
        Discard();
        _ = InvokeAsync(StateHasChanged);
    }

    /// <summary>The text of a run the script read back; the same entry point as the script's, for the tests of the component.</summary>
    internal Task HandleRunTextAsync(string runId, string text) => InvokeAsync(async () =>
    {
        if (_disposed || ReadOnly || !_index.Runs.TryGetValue(runId, out var run))
        {
            return;
        }

        var line = LineBreaks.Replace(text, " ");
        var shown = _runEdits.TryGetValue(runId, out var edit) ? edit : run.Text;
        if (string.Equals(line, shown, StringComparison.Ordinal))
        {
            return;
        }

        var wasEdited = edit is not null;
        if (string.Equals(line, run.Text, StringComparison.Ordinal))
        {
            _runEdits.Remove(runId);
        }
        else
        {
            _runEdits[runId] = line;
        }

        if (wasEdited != _runEdits.ContainsKey(runId))
        {
            StateHasChanged();
        }

        await OnChange.InvokeAsync(GetChangeSet());
    });

    private void Discard()
    {
        _runEdits.Clear();
        _fieldEdits.Clear();
        _drawingEdits.Clear();
        _generation++;
        CloseDrawing();
    }

    // ----- Runs ------------------------------------------------------------------------------------------

    private string RunClass(LyraDocumentRun run)
    {
        var keyed = run.StyleKey is null ? null : StyleClasses?.Invoke(run.StyleKey);
        return Css("lyra-document-editor__run", _runEdits.ContainsKey(run.Id) ? "lyra-document-editor__run--changed" : null, keyed);
    }

    // ----- Fields ----------------------------------------------------------------------------------------

    private string? ValueOf(LyraDocumentField field)
        => _fieldEdits.TryGetValue(field.Id, out var edit) ? edit : DocumentEditorIndex.Normalize(field.Value);

    private DateOnly? DateOf(LyraDocumentField field)
        => ValueOf(field) is { } value ? DateOnly.ParseExact(value, DocumentEditorIndex.DateFormat, CultureInfo.InvariantCulture) : null;

    private decimal? NumberOf(LyraDocumentField field)
        => ValueOf(field) is { } value ? decimal.Parse(value, CultureInfo.InvariantCulture) : null;

    private string? FieldValueText(LyraDocumentField field) => ValueOf(field) is not { } value
        ? null
        : field.Kind switch
        {
            LyraDocumentFieldKind.Date => DateOf(field)!.Value.ToString("d", Format),
            LyraDocumentFieldKind.Number => NumberOf(field)!.Value.ToString(Format),
            _ => value
        };

    private string FieldText(LyraDocumentField field) => FieldValueText(field) ?? Localize("DocumentEditorFieldEmpty");

    private string FieldValueClass(LyraDocumentField field)
        => CssClassBuilder.Combine(["lyra-document-editor__chip-value", ValueOf(field) is null ? "lyra-document-editor__chip-value--empty" : null]);

    private string FieldChipClass(LyraDocumentField field, bool readOnly)
        => CssClassBuilder.Combine([
            "lyra-document-editor__chip",
            readOnly ? "lyra-document-editor__chip--readonly" : null,
            _fieldEdits.ContainsKey(field.Id) ? "lyra-document-editor__chip--changed" : null
        ]);

    private static IReadOnlyList<LyraOption<string>> OptionsOf(LyraDocumentField field)
        => [.. (field.Items ?? []).Select(item => new LyraOption<string>(item, item))];

    private static Task<IReadOnlyList<LyraOption<string>>> SearchItemsAsync(LyraDocumentField field, string text)
        => Task.FromResult<IReadOnlyList<LyraOption<string>>>([.. OptionsOf(field).Where(option => option.Text.Contains(text, StringComparison.OrdinalIgnoreCase))]);

    private Task ChooseDateAsync(LyraDocumentField field, DateOnly? date)
        => ChooseAsync(field, date?.ToString(DocumentEditorIndex.DateFormat, CultureInfo.InvariantCulture));

    private Task ChooseNumberAsync(LyraDocumentField field, decimal? number)
        => ChooseAsync(field, number?.ToString(CultureInfo.InvariantCulture));

    private async Task ChooseAsync(LyraDocumentField field, string? chosen)
    {
        var value = DocumentEditorIndex.Normalize(chosen);
        if (DocumentEditorIndex.SameValue(field.Kind, value, ValueOf(field)))
        {
            return;
        }

        if (DocumentEditorIndex.SameValue(field.Kind, value, DocumentEditorIndex.Normalize(field.Value)))
        {
            _fieldEdits.Remove(field.Id);
        }
        else
        {
            _fieldEdits[field.Id] = value;
        }

        await OnChange.InvokeAsync(GetChangeSet());
    }

    // ----- Drawings --------------------------------------------------------------------------------------

    private LyraDocumentDrawing? DrawingOf(LyraDocumentBlock block)
        => _drawingEdits.TryGetValue(block.Id, out var edit) ? edit.Drawing : block.Drawing;

    private void OpenDrawing(LyraDocumentBlock block)
    {
        var drawing = DrawingOf(block);
        _draftBlock = block;
        _draft = drawing?.Strokes ?? [];
        _draftWidthPt = drawing?.WidthPt ?? DefaultDrawingWidthPt;
        _draftHeightPt = drawing?.HeightPt ?? DefaultDrawingHeightPt;
    }

    private void CancelDrawing() => CloseDrawing();

    private void CloseDrawing()
    {
        _draftBlock = null;
        _draftCanvas = null;
        _draft = [];
        _draftWidthPt = DefaultDrawingWidthPt;
        _draftHeightPt = DefaultDrawingHeightPt;
    }

    private async Task ApplyDrawingAsync()
    {
        var block = _draftBlock!;
        var drawing = new LyraDocumentDrawing(_draft, _draftWidthPt, _draftHeightPt);
        var png = await _draftCanvas!.ExportPngAsync(DocumentEditorIndex.Pixels(drawing.WidthPt), DocumentEditorIndex.Pixels(drawing.HeightPt));
        _drawingEdits[block.Id] = (drawing, png);
        CloseDrawing();
        await OnChange.InvokeAsync(GetChangeSet());
    }

    private static double SheetWidth(LyraDocumentDrawing drawing) => drawing.WidthPt * 96d / 72d;

    private static double SheetHeight(LyraDocumentDrawing drawing) => drawing.HeightPt * 96d / 72d;

    // A line is as wide as its width says at LyraInkStroke.ReferenceWidth, scaled to the sheet.
    private static double LineWidth(LyraInkStroke stroke, LyraDocumentDrawing drawing)
        => stroke.Width * SheetWidth(drawing) / LyraInkStroke.ReferenceWidth;

    private static string PointsOf(LyraInkStroke stroke, LyraDocumentDrawing drawing)
        => string.Join(' ', stroke.Points.Select(point => $"{Number(point.X * SheetWidth(drawing))},{Number(point.Y * SheetHeight(drawing))}"));

    private static string Number(double value) => value.ToString("0.##", CultureInfo.InvariantCulture);
}

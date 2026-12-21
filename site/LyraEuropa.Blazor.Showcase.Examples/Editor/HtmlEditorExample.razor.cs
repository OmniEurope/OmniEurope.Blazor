using Microsoft.AspNetCore.Components;
using LyraEuropa.Blazor.Components;

namespace LyraEuropa.Blazor.Showcase.Examples.Editor;

/// <summary>The HTML editor with a toolbar the page picks, reorders, trims and extends, and the HTML it binds.</summary>
public partial class HtmlEditorExample
{
    private static readonly IReadOnlyList<LyraHtmlEditorCommand> EssentialCommands =
    [
        LyraHtmlEditorCommands.BlockFormat,
        LyraHtmlEditorCommands.Separator,
        LyraHtmlEditorCommands.Bold,
        LyraHtmlEditorCommands.Italic,
        LyraHtmlEditorCommands.Link,
        LyraHtmlEditorCommands.Separator,
        LyraHtmlEditorCommands.BulletList,
        LyraHtmlEditorCommands.NumberedList,
        LyraHtmlEditorCommands.Separator,
        LyraHtmlEditorCommands.Undo,
        LyraHtmlEditorCommands.Redo,
        LyraHtmlEditorCommands.ToggleSource
    ];

    private static readonly IReadOnlyList<LyraHtmlEditorCommand> ReorderedCommands =
    [
        LyraHtmlEditorCommands.Undo,
        LyraHtmlEditorCommands.Redo,
        LyraHtmlEditorCommands.ToggleSource,
        LyraHtmlEditorCommands.Separator,
        .. LyraHtmlEditorCommands.Default
            .Where(command => command.Action is not (LyraHtmlEditorAction.Undo or LyraHtmlEditorAction.Redo or LyraHtmlEditorAction.ToggleSource))
            .Reverse()
    ];

    // A command without an icon shows its label as text; each one appends its paragraph at the end.
    private static readonly IReadOnlyList<LyraHtmlEditorCommand> CustomTools =
    [
        LyraHtmlEditorCommand.Create("append-signature", "Add the signature", context => context.SetHtmlAsync(context.Html + "<p>The files department</p>")),
        LyraHtmlEditorCommand.Create("append-reference", "Insert the reference", context => context.SetHtmlAsync(context.Html + "<p>Reference: D-2401</p>"))
    ];

    // A command of the page: it inserts at the caret, in the face on display, and goes through the sanitising
    // and the history of the editor like a built-in command.
    private static readonly LyraHtmlEditorCommand SignatureCommand = LyraHtmlEditorCommand.Create(
        "signature",
        "Insert the signature at the caret",
        context => context.InsertHtmlAsync("<p><em>The files department</em></p>"),
        LyraIconName.Edit);

    private IReadOnlyList<LyraHtmlEditorCommand> _commands = [];

    private (HtmlEditorToolbarChoice Toolbar, bool Signature, bool Tools, LyraHtmlEditorAction[] Hidden)? _key;

    /// <summary>The HTML the editor binds.</summary>
    [Parameter]
    public string Body { get; set; } = HtmlEditorSamples.Letter;

    /// <summary>Raised with the HTML after each change, already sanitised.</summary>
    [Parameter]
    public EventCallback<string> BodyChanged { get; set; }

    /// <summary>The face on display: the formatted document or its HTML source.</summary>
    [Parameter]
    public LyraHtmlEditorMode Mode { get; set; } = LyraHtmlEditorMode.Visual;

    /// <summary>Raised when the face changes, by the setting or by the Source button of the toolbar.</summary>
    [Parameter]
    public EventCallback<LyraHtmlEditorMode> ModeChanged { get; set; }

    /// <summary>The toolbar the editor starts from.</summary>
    [Parameter]
    public HtmlEditorToolbarChoice Toolbar { get; set; }

    /// <summary>Adds the command of the page, which inserts a signature at the caret, at the end of the toolbar.</summary>
    [Parameter]
    public bool ShowSignatureCommand { get; set; } = true;

    /// <summary>Adds two commands labelled in text after the toolbar.</summary>
    [Parameter]
    public bool ShowCustomTools { get; set; }

    /// <summary>The commands left out of the toolbar, whatever the toolbar chosen.</summary>
    [Parameter]
    public IReadOnlyCollection<LyraHtmlEditorAction> HiddenActions { get; set; } = [];

    /// <summary>Folds the toolbar on two rows, the rest going to its overflow menu.</summary>
    [Parameter]
    public bool LimitToolbarRows { get; set; } = true;

    /// <summary>Writes the name of each command next to its icon.</summary>
    [Parameter]
    public bool ToolbarLabels { get; set; } = true;

    /// <summary>In the source face, renders the sanitised markup under the text area.</summary>
    [Parameter]
    public bool ShowPreview { get; set; } = true;

    /// <summary>Locks the document, the source and every command.</summary>
    [Parameter]
    public bool Disabled { get; set; }

    /// <summary>The lines of the source and the minimum height of the document.</summary>
    [Parameter]
    public int Rows { get; set; } = 10;

    private IReadOnlyList<LyraHtmlEditorCommand> ActiveCommands => _commands;

    /// <summary>Builds the toolbar again only when a setting changes, so it is not redrawn on every render.</summary>
    protected override void OnParametersSet()
    {
        var hidden = HiddenActions.Order().ToArray();
        if (_key is { } known && known.Toolbar == Toolbar && known.Signature == ShowSignatureCommand
            && known.Tools == ShowCustomTools && known.Hidden.SequenceEqual(hidden))
        {
            return;
        }

        _key = (Toolbar, ShowSignatureCommand, ShowCustomTools, hidden);
        IReadOnlyList<LyraHtmlEditorCommand> baseCommands = Toolbar switch
        {
            HtmlEditorToolbarChoice.Essential => EssentialCommands,
            HtmlEditorToolbarChoice.Reordered => ReorderedCommands,
            _ => LyraHtmlEditorCommands.Default
        };
        List<LyraHtmlEditorCommand> commands = [.. baseCommands.Where(command => !hidden.Contains(command.Action))];
        if (ShowSignatureCommand)
        {
            commands.AddRange([LyraHtmlEditorCommands.Separator, SignatureCommand]);
        }

        if (ShowCustomTools)
        {
            commands.AddRange([LyraHtmlEditorCommands.Separator, .. CustomTools]);
        }

        _commands = commands;
    }

    private Task NotifyBodyAsync() => BodyChanged.InvokeAsync(Body);

    private Task NotifyModeAsync() => ModeChanged.InvokeAsync(Mode);

    private async Task ResetBodyAsync()
    {
        Body = HtmlEditorSamples.Letter;
        await BodyChanged.InvokeAsync(Body);
    }

    private async Task ClearBodyAsync()
    {
        Body = string.Empty;
        await BodyChanged.InvokeAsync(Body);
    }
}

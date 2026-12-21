using LyraEuropa.Blazor.Components;

namespace LyraEuropa.Blazor.Showcase.Examples.Editor;

/// <summary>An editor with the special characters command, inside a dialog.</summary>
public partial class HtmlEditorDialogExample
{
    private static readonly IReadOnlyList<LyraHtmlEditorCommand> DialogCommands =
    [
        LyraHtmlEditorCommands.Bold, LyraHtmlEditorCommands.Italic, LyraHtmlEditorCommands.Separator,
        LyraHtmlEditorCommands.InsertSpecialCharacter
    ];

    private bool Open { get; set; }

    private string Body { get; set; } = "<p>Some text.</p>";
}

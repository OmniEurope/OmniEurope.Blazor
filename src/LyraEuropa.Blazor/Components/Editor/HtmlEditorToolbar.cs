using System.Collections.Frozen;

namespace LyraEuropa.Blazor.Components;

/// <summary>
/// How the commands of an <see cref="LyraHtmlEditor"/> are drawn: their groups, resource keys, icons,
/// pressed and disabled states, the choices of its lists, and the name the surface script knows each
/// built-in action by.
/// </summary>
internal static class HtmlEditorToolbar
{
    /// <summary>The blocks of <see cref="LyraHtmlEditorAction.BlockFormat"/>: the tag and the resource key of its name.</summary>
    internal static readonly (string Value, string Key)[] BlockFormats =
    [
        ("p", "HtmlEditorParagraph"), ("h1", "HtmlEditorHeading1"), ("h2", "HtmlEditorHeading2"),
        ("h3", "HtmlEditorHeading3"), ("h4", "HtmlEditorHeading4")
    ];

    /// <summary>The sizes of <see cref="LyraHtmlEditorAction.FontSize"/>: the value and the resource key of its name.</summary>
    internal static readonly (string Value, string Key)[] FontSizes =
    [
        ("small", "HtmlEditorFontSizeSmall"), ("normal", "HtmlEditorFontSizeNormal"),
        ("large", "HtmlEditorFontSizeLarge"), ("xlarge", "HtmlEditorFontSizeXLarge")
    ];

    /// <summary>
    /// The toolbar cut at its separators into groups of commands, none empty: a separator at either end
    /// or next to another one draws nothing. Each group after the first is drawn with its separator
    /// before it, so a separator always stays with the group it opens and never ends a row of a wrapped
    /// toolbar; the one that would start a row falls outside the toolbar and is clipped.
    /// </summary>
    internal static List<List<LyraHtmlEditorCommand>> Groups(IReadOnlyList<LyraHtmlEditorCommand> commands)
    {
        var groups = new List<List<LyraHtmlEditorCommand>>();
        var current = new List<LyraHtmlEditorCommand>();
        foreach (var command in commands)
        {
            if (command.Action != LyraHtmlEditorAction.Separator)
            {
                current.Add(command);
            }
            else if (current.Count > 0)
            {
                groups.Add(current);
                current = [];
            }
        }

        if (current.Count > 0)
        {
            groups.Add(current);
        }

        return groups;
    }

    /// <summary>Whether a command sits in the "more" menu rather than the bar: placed there, and not a list.</summary>
    internal static bool InMenu(LyraHtmlEditorCommand command) => command.Overflow
        && command.Action is not (LyraHtmlEditorAction.Separator or LyraHtmlEditorAction.BlockFormat
            or LyraHtmlEditorAction.FontSize or LyraHtmlEditorAction.ChangeCase);

    /// <summary>The name the surface script knows a built-in action by.</summary>
    internal static string ScriptName(LyraHtmlEditorAction action) => action.ToString().ToLowerInvariant();

    /// <summary>Whether the action works on the table at the caret.</summary>
    internal static bool IsTableAction(LyraHtmlEditorAction action) =>
        action is >= LyraHtmlEditorAction.AddRowAbove and <= LyraHtmlEditorAction.SetCellSpan;

    /// <summary>
    /// Whether the command cannot run now: the editor is locked, the command's own
    /// <see cref="LyraHtmlEditorCommand.Enabled"/> refuses the selection, the history is empty, the action
    /// needs the visual face, or a table action finds no table at the caret.
    /// </summary>
    internal static bool IsDisabled(LyraHtmlEditorCommand command, bool locked, LyraHtmlEditorMode mode,
        LyraHtmlEditorSelection? caret, HtmlEditorFormatState format, bool canUndo, bool canRedo) => locked
        || (command.Enabled is { } enabled && !enabled(mode == LyraHtmlEditorMode.Visual ? caret : null))
        || command.Action switch
    {
        LyraHtmlEditorAction.Undo => !canUndo,
        LyraHtmlEditorAction.Redo => !canRedo,
        LyraHtmlEditorAction.Unlink or LyraHtmlEditorAction.ClearFormatting
            or LyraHtmlEditorAction.ChangeCase or LyraHtmlEditorAction.ShowBlocks => mode == LyraHtmlEditorMode.Source,
        LyraHtmlEditorAction.Cut or LyraHtmlEditorAction.Copy or LyraHtmlEditorAction.Paste
            or LyraHtmlEditorAction.InsertParagraph => mode == LyraHtmlEditorMode.Source,
        _ when IsTableAction(command.Action) => mode == LyraHtmlEditorMode.Source || !format.Marks.Contains("intable"),
        _ => false
    };

    /// <summary>The resource key of the name of a built-in action; custom commands share one.</summary>
    internal static string LabelKey(LyraHtmlEditorAction action) =>
        LabelKeys.TryGetValue(action, out var key) ? key : "HtmlEditorCustomCommand";

    /// <summary>The resource key of the name of each built-in action.</summary>
    private static readonly FrozenDictionary<LyraHtmlEditorAction, string> LabelKeys =
        new Dictionary<LyraHtmlEditorAction, string>
        {
            [LyraHtmlEditorAction.Bold] = "HtmlEditorBold",
            [LyraHtmlEditorAction.Italic] = "HtmlEditorItalic",
            [LyraHtmlEditorAction.Underline] = "HtmlEditorUnderline",
            [LyraHtmlEditorAction.Strikethrough] = "HtmlEditorStrikethrough",
            [LyraHtmlEditorAction.Subscript] = "HtmlEditorSubscript",
            [LyraHtmlEditorAction.Superscript] = "HtmlEditorSuperscript",
            [LyraHtmlEditorAction.InlineCode] = "HtmlEditorInlineCode",
            [LyraHtmlEditorAction.BlockFormat] = "HtmlEditorBlockFormat",
            [LyraHtmlEditorAction.FontSize] = "HtmlEditorFontSize",
            [LyraHtmlEditorAction.BulletList] = "HtmlEditorBulletList",
            [LyraHtmlEditorAction.NumberedList] = "HtmlEditorNumberedList",
            [LyraHtmlEditorAction.Indent] = "HtmlEditorIndent",
            [LyraHtmlEditorAction.Outdent] = "HtmlEditorOutdent",
            [LyraHtmlEditorAction.Quote] = "HtmlEditorQuote",
            [LyraHtmlEditorAction.CodeBlock] = "HtmlEditorCodeBlock",
            [LyraHtmlEditorAction.Link] = "HtmlEditorLink",
            [LyraHtmlEditorAction.Unlink] = "HtmlEditorUnlink",
            [LyraHtmlEditorAction.AlignLeft] = "HtmlEditorAlignLeft",
            [LyraHtmlEditorAction.AlignCenter] = "HtmlEditorAlignCenter",
            [LyraHtmlEditorAction.AlignRight] = "HtmlEditorAlignRight",
            [LyraHtmlEditorAction.AlignJustify] = "HtmlEditorAlignJustify",
            [LyraHtmlEditorAction.InsertTable] = "HtmlEditorInsertTable",
            [LyraHtmlEditorAction.ClearFormatting] = "HtmlEditorClearFormatting",
            [LyraHtmlEditorAction.Undo] = "HtmlEditorUndo",
            [LyraHtmlEditorAction.Redo] = "HtmlEditorRedo",
            [LyraHtmlEditorAction.ToggleSource] = "HtmlEditorSource",
            [LyraHtmlEditorAction.Cut] = "HtmlEditorCut",
            [LyraHtmlEditorAction.Copy] = "HtmlEditorCopy",
            [LyraHtmlEditorAction.Paste] = "HtmlEditorPaste",
            [LyraHtmlEditorAction.InsertParagraph] = "HtmlEditorInsertParagraph",
            [LyraHtmlEditorAction.AddRowAbove] = "HtmlEditorAddRowAbove",
            [LyraHtmlEditorAction.AddRowBelow] = "HtmlEditorAddRowBelow",
            [LyraHtmlEditorAction.DeleteRow] = "HtmlEditorDeleteRow",
            [LyraHtmlEditorAction.AddColumnBefore] = "HtmlEditorAddColumnBefore",
            [LyraHtmlEditorAction.AddColumnAfter] = "HtmlEditorAddColumnAfter",
            [LyraHtmlEditorAction.DeleteColumn] = "HtmlEditorDeleteColumn",
            [LyraHtmlEditorAction.MergeCellRight] = "HtmlEditorMergeCellRight",
            [LyraHtmlEditorAction.MergeCellDown] = "HtmlEditorMergeCellDown",
            [LyraHtmlEditorAction.SplitCell] = "HtmlEditorSplitCell",
            [LyraHtmlEditorAction.SetCellSpan] = "HtmlEditorSetCellSpan",
            [LyraHtmlEditorAction.ChangeCase] = "HtmlEditorChangeCase",
            [LyraHtmlEditorAction.InsertSpecialCharacter] = "HtmlEditorInsertSpecialCharacter",
            [LyraHtmlEditorAction.ImportTable] = "HtmlEditorImportTable",
            [LyraHtmlEditorAction.ShowBlocks] = "HtmlEditorShowBlocks",
            [LyraHtmlEditorAction.Highlight] = "HtmlEditorHighlight",
        }.ToFrozenDictionary();

    /// <summary>The icon of a command: its own, or the one of its built-in action, or none.</summary>
    internal static LyraIconName? IconOf(LyraHtmlEditorCommand command) =>
        command.Icon ?? (Icons.TryGetValue(command.Action, out var icon) ? icon : null);

    /// <summary>The icon of each built-in action that has one.</summary>
    private static readonly FrozenDictionary<LyraHtmlEditorAction, LyraIconName> Icons =
        new Dictionary<LyraHtmlEditorAction, LyraIconName>
        {
            [LyraHtmlEditorAction.Bold] = LyraIconName.TextB,
            [LyraHtmlEditorAction.Italic] = LyraIconName.TextItalic,
            [LyraHtmlEditorAction.Underline] = LyraIconName.TextUnderline,
            [LyraHtmlEditorAction.Strikethrough] = LyraIconName.TextStrikethrough,
            [LyraHtmlEditorAction.Subscript] = LyraIconName.TextSubscript,
            [LyraHtmlEditorAction.Superscript] = LyraIconName.TextSuperscript,
            [LyraHtmlEditorAction.InlineCode] = LyraIconName.Code,
            [LyraHtmlEditorAction.BulletList] = LyraIconName.ListBullets,
            [LyraHtmlEditorAction.NumberedList] = LyraIconName.NumberedList,
            [LyraHtmlEditorAction.Indent] = LyraIconName.TextIndent,
            [LyraHtmlEditorAction.Outdent] = LyraIconName.TextOutdent,
            [LyraHtmlEditorAction.Quote] = LyraIconName.Quotes,
            [LyraHtmlEditorAction.CodeBlock] = LyraIconName.CodeBlock,
            [LyraHtmlEditorAction.Link] = LyraIconName.Link,
            [LyraHtmlEditorAction.Unlink] = LyraIconName.LinkBreak,
            [LyraHtmlEditorAction.AlignLeft] = LyraIconName.TextAlignLeft,
            [LyraHtmlEditorAction.AlignCenter] = LyraIconName.TextAlignCenter,
            [LyraHtmlEditorAction.AlignRight] = LyraIconName.TextAlignRight,
            [LyraHtmlEditorAction.AlignJustify] = LyraIconName.TextAlignJustify,
            [LyraHtmlEditorAction.InsertTable] = LyraIconName.Table,
            [LyraHtmlEditorAction.ClearFormatting] = LyraIconName.Eraser,
            [LyraHtmlEditorAction.Undo] = LyraIconName.ArrowUUpLeft,
            [LyraHtmlEditorAction.Redo] = LyraIconName.ArrowUUpRight,
            [LyraHtmlEditorAction.ToggleSource] = LyraIconName.FileHtml,
            [LyraHtmlEditorAction.Copy] = LyraIconName.Copy,
            [LyraHtmlEditorAction.InsertSpecialCharacter] = LyraIconName.Smiley,
            [LyraHtmlEditorAction.ImportTable] = LyraIconName.Upload,
            [LyraHtmlEditorAction.ShowBlocks] = LyraIconName.Rows,
            [LyraHtmlEditorAction.Highlight] = LyraIconName.Highlighter,
        }.ToFrozenDictionary();

    /// <summary>The pressed state of a toggle, from the formatting at the caret; null for a plain action.</summary>
    internal static string? PressedOf(LyraHtmlEditorCommand command, LyraHtmlEditorMode mode,
        LyraHtmlEditorSelection? caret, HtmlEditorFormatState format, bool showBlocks)
    {
        if (command.Pressed is { } pressed)
        {
            return pressed(mode == LyraHtmlEditorMode.Visual ? caret : null) ? "true" : "false";
        }

        if (command.Action == LyraHtmlEditorAction.ToggleSource)
        {
            return mode == LyraHtmlEditorMode.Source ? "true" : "false";
        }

        if (command.Action == LyraHtmlEditorAction.ShowBlocks)
        {
            return showBlocks ? "true" : "false";
        }

        if (mode != LyraHtmlEditorMode.Visual)
        {
            return null;
        }

        return command.Action switch
        {
            LyraHtmlEditorAction.AlignLeft => Pressed(format.Align == "left"),
            LyraHtmlEditorAction.AlignCenter => Pressed(format.Align == "center"),
            LyraHtmlEditorAction.AlignRight => Pressed(format.Align == "right"),
            LyraHtmlEditorAction.AlignJustify => Pressed(format.Align == "justify"),
            LyraHtmlEditorAction.Bold or LyraHtmlEditorAction.Italic or LyraHtmlEditorAction.Underline
                or LyraHtmlEditorAction.Strikethrough or LyraHtmlEditorAction.Subscript or LyraHtmlEditorAction.Superscript
                or LyraHtmlEditorAction.InlineCode or LyraHtmlEditorAction.BulletList or LyraHtmlEditorAction.NumberedList
                or LyraHtmlEditorAction.Quote or LyraHtmlEditorAction.CodeBlock or LyraHtmlEditorAction.Link
                or LyraHtmlEditorAction.Highlight
                => Pressed(format.Marks.Contains(ScriptName(command.Action))),
            _ => null
        };

        static string Pressed(bool value) => value ? "true" : "false";
    }
}

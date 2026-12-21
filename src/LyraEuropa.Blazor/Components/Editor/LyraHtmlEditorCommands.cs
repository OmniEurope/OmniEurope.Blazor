namespace LyraEuropa.Blazor.Components;

/// <summary>The built-in commands of <see cref="LyraHtmlEditor"/> and the toolbars made of them.</summary>
public static class LyraHtmlEditorCommands
{
    /// <summary>The built-in <see cref="LyraHtmlEditorAction.BlockFormat"/> command, named <c>block-format</c>.</summary>
    public static LyraHtmlEditorCommand BlockFormat { get; } = new("block-format", LyraHtmlEditorAction.BlockFormat);

    /// <summary>The built-in <see cref="LyraHtmlEditorAction.FontSize"/> command, named <c>font-size</c>.</summary>
    public static LyraHtmlEditorCommand FontSize { get; } = new("font-size", LyraHtmlEditorAction.FontSize);

    /// <summary>The built-in <see cref="LyraHtmlEditorAction.Bold"/> command, named <c>bold</c>.</summary>
    public static LyraHtmlEditorCommand Bold { get; } = new("bold", LyraHtmlEditorAction.Bold);

    /// <summary>The built-in <see cref="LyraHtmlEditorAction.Italic"/> command, named <c>italic</c>.</summary>
    public static LyraHtmlEditorCommand Italic { get; } = new("italic", LyraHtmlEditorAction.Italic);

    /// <summary>The built-in <see cref="LyraHtmlEditorAction.Underline"/> command, named <c>underline</c>.</summary>
    public static LyraHtmlEditorCommand Underline { get; } = new("underline", LyraHtmlEditorAction.Underline);

    /// <summary>The built-in <see cref="LyraHtmlEditorAction.Strikethrough"/> command, named <c>strikethrough</c>.</summary>
    public static LyraHtmlEditorCommand Strikethrough { get; } = new("strikethrough", LyraHtmlEditorAction.Strikethrough);

    /// <summary>The built-in <see cref="LyraHtmlEditorAction.Subscript"/> command, named <c>sub</c>.</summary>
    public static LyraHtmlEditorCommand Subscript { get; } = new("sub", LyraHtmlEditorAction.Subscript);

    /// <summary>The built-in <see cref="LyraHtmlEditorAction.Superscript"/> command, named <c>sup</c>.</summary>
    public static LyraHtmlEditorCommand Superscript { get; } = new("sup", LyraHtmlEditorAction.Superscript);

    /// <summary>The built-in <see cref="LyraHtmlEditorAction.InlineCode"/> command, named <c>inline-code</c>.</summary>
    public static LyraHtmlEditorCommand InlineCode { get; } = new("inline-code", LyraHtmlEditorAction.InlineCode);

    /// <summary>The built-in <see cref="LyraHtmlEditorAction.BulletList"/> command, named <c>bullet-list</c>.</summary>
    public static LyraHtmlEditorCommand BulletList { get; } = new("bullet-list", LyraHtmlEditorAction.BulletList);

    /// <summary>The built-in <see cref="LyraHtmlEditorAction.NumberedList"/> command, named <c>numbered-list</c>.</summary>
    public static LyraHtmlEditorCommand NumberedList { get; } = new("numbered-list", LyraHtmlEditorAction.NumberedList);

    /// <summary>The built-in <see cref="LyraHtmlEditorAction.Indent"/> command, named <c>indent</c>.</summary>
    public static LyraHtmlEditorCommand Indent { get; } = new("indent", LyraHtmlEditorAction.Indent);

    /// <summary>The built-in <see cref="LyraHtmlEditorAction.Outdent"/> command, named <c>outdent</c>.</summary>
    public static LyraHtmlEditorCommand Outdent { get; } = new("outdent", LyraHtmlEditorAction.Outdent);

    /// <summary>The built-in <see cref="LyraHtmlEditorAction.Quote"/> command, named <c>quote</c>.</summary>
    public static LyraHtmlEditorCommand Quote { get; } = new("quote", LyraHtmlEditorAction.Quote);

    /// <summary>The built-in <see cref="LyraHtmlEditorAction.CodeBlock"/> command, named <c>code-block</c>.</summary>
    public static LyraHtmlEditorCommand CodeBlock { get; } = new("code-block", LyraHtmlEditorAction.CodeBlock);

    /// <summary>The built-in <see cref="LyraHtmlEditorAction.Link"/> command, named <c>link</c>.</summary>
    public static LyraHtmlEditorCommand Link { get; } = new("link", LyraHtmlEditorAction.Link);

    /// <summary>The built-in <see cref="LyraHtmlEditorAction.Unlink"/> command, named <c>unlink</c>.</summary>
    public static LyraHtmlEditorCommand Unlink { get; } = new("unlink", LyraHtmlEditorAction.Unlink);

    /// <summary>The built-in <see cref="LyraHtmlEditorAction.AlignLeft"/> command, named <c>align-left</c>.</summary>
    public static LyraHtmlEditorCommand AlignLeft { get; } = new("align-left", LyraHtmlEditorAction.AlignLeft);

    /// <summary>The built-in <see cref="LyraHtmlEditorAction.AlignCenter"/> command, named <c>align-center</c>.</summary>
    public static LyraHtmlEditorCommand AlignCenter { get; } = new("align-center", LyraHtmlEditorAction.AlignCenter);

    /// <summary>The built-in <see cref="LyraHtmlEditorAction.AlignRight"/> command, named <c>align-right</c>.</summary>
    public static LyraHtmlEditorCommand AlignRight { get; } = new("align-right", LyraHtmlEditorAction.AlignRight);

    /// <summary>The built-in <see cref="LyraHtmlEditorAction.AlignJustify"/> command, named <c>align-justify</c>.</summary>
    public static LyraHtmlEditorCommand AlignJustify { get; } = new("align-justify", LyraHtmlEditorAction.AlignJustify);

    /// <summary>The built-in <see cref="LyraHtmlEditorAction.InsertTable"/> command, named <c>insert-table</c>.</summary>
    public static LyraHtmlEditorCommand InsertTable { get; } = new("insert-table", LyraHtmlEditorAction.InsertTable);

    /// <summary>The built-in <see cref="LyraHtmlEditorAction.ClearFormatting"/> command, named <c>clear-formatting</c>.</summary>
    public static LyraHtmlEditorCommand ClearFormatting { get; } = new("clear-formatting", LyraHtmlEditorAction.ClearFormatting);

    /// <summary>The built-in <see cref="LyraHtmlEditorAction.Undo"/> command, named <c>undo</c>.</summary>
    public static LyraHtmlEditorCommand Undo { get; } = new("undo", LyraHtmlEditorAction.Undo);

    /// <summary>The built-in <see cref="LyraHtmlEditorAction.Redo"/> command, named <c>redo</c>.</summary>
    public static LyraHtmlEditorCommand Redo { get; } = new("redo", LyraHtmlEditorAction.Redo);

    /// <summary>The built-in <see cref="LyraHtmlEditorAction.ToggleSource"/> command, named <c>toggle-source</c>.</summary>
    public static LyraHtmlEditorCommand ToggleSource { get; } = new("toggle-source", LyraHtmlEditorAction.ToggleSource);

    /// <summary>The built-in <see cref="LyraHtmlEditorAction.Cut"/> command, named <c>cut</c>.</summary>
    public static LyraHtmlEditorCommand Cut { get; } = new("cut", LyraHtmlEditorAction.Cut);

    /// <summary>The built-in <see cref="LyraHtmlEditorAction.Copy"/> command, named <c>copy</c>.</summary>
    public static LyraHtmlEditorCommand Copy { get; } = new("copy", LyraHtmlEditorAction.Copy);

    /// <summary>The built-in <see cref="LyraHtmlEditorAction.Paste"/> command, named <c>paste</c>.</summary>
    public static LyraHtmlEditorCommand Paste { get; } = new("paste", LyraHtmlEditorAction.Paste);

    /// <summary>The built-in <see cref="LyraHtmlEditorAction.InsertParagraph"/> command, named <c>insert-paragraph</c>.</summary>
    public static LyraHtmlEditorCommand InsertParagraph { get; } = new("insert-paragraph", LyraHtmlEditorAction.InsertParagraph);

    /// <summary>The built-in <see cref="LyraHtmlEditorAction.AddRowAbove"/> command, named <c>add-row-above</c>.</summary>
    public static LyraHtmlEditorCommand AddRowAbove { get; } = new("add-row-above", LyraHtmlEditorAction.AddRowAbove);

    /// <summary>The built-in <see cref="LyraHtmlEditorAction.AddRowBelow"/> command, named <c>add-row-below</c>.</summary>
    public static LyraHtmlEditorCommand AddRowBelow { get; } = new("add-row-below", LyraHtmlEditorAction.AddRowBelow);

    /// <summary>The built-in <see cref="LyraHtmlEditorAction.DeleteRow"/> command, named <c>delete-row</c>.</summary>
    public static LyraHtmlEditorCommand DeleteRow { get; } = new("delete-row", LyraHtmlEditorAction.DeleteRow);

    /// <summary>The built-in <see cref="LyraHtmlEditorAction.AddColumnBefore"/> command, named <c>add-column-before</c>.</summary>
    public static LyraHtmlEditorCommand AddColumnBefore { get; } = new("add-column-before", LyraHtmlEditorAction.AddColumnBefore);

    /// <summary>The built-in <see cref="LyraHtmlEditorAction.AddColumnAfter"/> command, named <c>add-column-after</c>.</summary>
    public static LyraHtmlEditorCommand AddColumnAfter { get; } = new("add-column-after", LyraHtmlEditorAction.AddColumnAfter);

    /// <summary>The built-in <see cref="LyraHtmlEditorAction.DeleteColumn"/> command, named <c>delete-column</c>.</summary>
    public static LyraHtmlEditorCommand DeleteColumn { get; } = new("delete-column", LyraHtmlEditorAction.DeleteColumn);

    /// <summary>The built-in <see cref="LyraHtmlEditorAction.MergeCellRight"/> command, named <c>merge-cell-right</c>.</summary>
    public static LyraHtmlEditorCommand MergeCellRight { get; } = new("merge-cell-right", LyraHtmlEditorAction.MergeCellRight);

    /// <summary>The built-in <see cref="LyraHtmlEditorAction.MergeCellDown"/> command, named <c>merge-cell-down</c>.</summary>
    public static LyraHtmlEditorCommand MergeCellDown { get; } = new("merge-cell-down", LyraHtmlEditorAction.MergeCellDown);

    /// <summary>The built-in <see cref="LyraHtmlEditorAction.SplitCell"/> command, named <c>split-cell</c>.</summary>
    public static LyraHtmlEditorCommand SplitCell { get; } = new("split-cell", LyraHtmlEditorAction.SplitCell);

    /// <summary>The built-in <see cref="LyraHtmlEditorAction.ChangeCase"/> command, named <c>change-case</c>.</summary>
    public static LyraHtmlEditorCommand ChangeCase { get; } = new("change-case", LyraHtmlEditorAction.ChangeCase);

    /// <summary>The built-in <see cref="LyraHtmlEditorAction.InsertSpecialCharacter"/> command, named <c>insert-special-character</c>.</summary>
    public static LyraHtmlEditorCommand InsertSpecialCharacter { get; } = new("insert-special-character", LyraHtmlEditorAction.InsertSpecialCharacter);

    /// <summary>The built-in <see cref="LyraHtmlEditorAction.ImportTable"/> command, named <c>import-table</c>.</summary>
    public static LyraHtmlEditorCommand ImportTable { get; } = new("import-table", LyraHtmlEditorAction.ImportTable);

    /// <summary>The built-in <see cref="LyraHtmlEditorAction.ShowBlocks"/> command, named <c>show-blocks</c>.</summary>
    public static LyraHtmlEditorCommand ShowBlocks { get; } = new("show-blocks", LyraHtmlEditorAction.ShowBlocks);

    /// <summary>The built-in <see cref="LyraHtmlEditorAction.Highlight"/> command, named <c>highlight</c>.</summary>
    public static LyraHtmlEditorCommand Highlight { get; } = new("highlight", LyraHtmlEditorAction.Highlight);

    /// <summary>A separator. Separators carry no state, so the same instance can appear several times.</summary>
    public static LyraHtmlEditorCommand Separator { get; } = new("separator", LyraHtmlEditorAction.Separator);

    /// <summary>
    /// The toolbar of <see cref="LyraHtmlEditor"/> when <see cref="LyraHtmlEditor.Commands"/> is not set:
    /// block format, inline formatting, lists, quote and code, link, alignment, clear formatting, history
    /// and the source switch.
    /// </summary>
    public static IReadOnlyList<LyraHtmlEditorCommand> Default { get; } =
    [
        BlockFormat, Separator,
        Bold, Italic, Underline, Strikethrough, Subscript, Superscript, InlineCode, Separator,
        BulletList, NumberedList, Outdent, Indent, Separator,
        Quote, CodeBlock, Link, Unlink, Separator,
        AlignLeft, AlignCenter, AlignRight, AlignJustify, Separator,
        ClearFormatting, Separator,
        Undo, Redo, Separator,
        ToggleSource
    ];

    /// <summary>
    /// The toolbar of a light word processor (an <see cref="LyraHtmlEditor"/> with <c>Sheet</c> and
    /// <c>ShowStatusBar</c>): styles and sizes, inline formatting, lists, alignment, a table, clear
    /// formatting and history.
    /// </summary>
    public static IReadOnlyList<LyraHtmlEditorCommand> Document { get; } =
    [
        BlockFormat, FontSize, Separator,
        Bold, Italic, Underline, Strikethrough, Separator,
        BulletList, NumberedList, Outdent, Indent, Separator,
        AlignLeft, AlignCenter, AlignRight, AlignJustify, Separator,
        InsertTable, Link, ClearFormatting, Separator,
        Undo, Redo
    ];

    /// <summary>
    /// The table commands, to append to a toolbar: insert a table, add and delete rows and
    /// columns, merge and split cells. Every one but the first acts on the cell at the caret.
    /// </summary>
    public static IReadOnlyList<LyraHtmlEditorCommand> Table { get; } =
    [
        InsertTable, Separator,
        AddRowAbove, AddRowBelow, DeleteRow, Separator,
        AddColumnBefore, AddColumnAfter, DeleteColumn, Separator,
        MergeCellRight, MergeCellDown, SplitCell
    ];

    /// <summary>The clipboard commands: cut, copy and paste.</summary>
    public static IReadOnlyList<LyraHtmlEditorCommand> Clipboard { get; } = [Cut, Copy, Paste];
}

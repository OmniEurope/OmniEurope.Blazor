namespace OmniEurope.Blazor.Components;

/// <summary>What a custom command of <see cref="OmniHtmlEditor"/> can read and change.</summary>
/// <remarks>
/// Every change goes through the editor: it is sanitised with the same allow-list as typed and
/// pasted content, recorded in the undo history and raised through <c>ValueChanged</c>.
/// </remarks>
public sealed class OmniHtmlEditorCommandContext
{
    private readonly IHtmlEditorDocument _editor;

    // The context names no command: the command already holds its own Execute delegate, and a back reference
    // would make the two public types depend on each other (cycle 6220, removed by the user decision of 2026-12-01).
    internal OmniHtmlEditorCommandContext(IHtmlEditorDocument editor) => _editor = editor;

    /// <summary>The current, sanitised value, including what was typed a moment ago.</summary>
    public string Html => _editor.CurrentHtml;

    /// <summary>The mode the editor is in.</summary>
    public OmniHtmlEditorMode Mode => _editor.CurrentMode;

    /// <summary>
    /// The last selection the visual face reported, or null in the source face or while nothing
    /// listens: the surface reports it only for <see cref="OmniHtmlEditor.SelectionChanged"/> or a
    /// command with <see cref="OmniHtmlEditorCommand.Pressed"/>.
    /// </summary>
    public OmniHtmlEditorSelection? Selection => _editor.CurrentSelection;

    /// <summary>
    /// The editable surface of the visual face, for a host script that changes the document itself
    /// (then calls <see cref="CommitDomAsync"/>); null in the source face.
    /// </summary>
    public ElementReference? SurfaceElement => _editor.SurfaceReference;

    /// <summary>
    /// Reads the visual surface after a host script changed it, sanitises it with the editor's
    /// allow-list and policy, and commits it: one undo step, and <c>ValueChanged</c> when it differs.
    /// What the sanitiser removed is also removed from the surface. Does nothing in the source face.
    /// </summary>
    public Task CommitDomAsync() => _editor.CommitSurfaceAsync();

    /// <summary>Inserts <paramref name="html"/> at the caret, replacing the selection.</summary>
    public Task InsertHtmlAsync(string html) => _editor.InsertHtmlAsync(html);

    /// <summary>Replaces the whole value.</summary>
    public Task SetHtmlAsync(string html) => _editor.ReplaceHtmlAsync(html);

    /// <summary>Runs a built-in action, as its toolbar command would.</summary>
    /// <param name="action">The action; <see cref="OmniHtmlEditorAction.Custom"/> and <see cref="OmniHtmlEditorAction.Separator"/> do nothing.</param>
    /// <param name="argument">The block tag for <see cref="OmniHtmlEditorAction.BlockFormat"/> (<c>p</c>, <c>h1</c> to <c>h4</c>), the size for <see cref="OmniHtmlEditorAction.FontSize"/> (<c>small</c>, <c>normal</c>, <c>large</c>, <c>xlarge</c>) or the address for <see cref="OmniHtmlEditorAction.Link"/>.</param>
    /// <exception cref="InvalidOperationException">The address of a <see cref="OmniHtmlEditorAction.Link"/> uses a scheme other than http, https, mailto or tel (a <c>javascript:</c> address, for one).</exception>
    public Task ExecuteAsync(OmniHtmlEditorAction action, string? argument = null) =>
        _editor.RunBuiltInAsync(action, argument);

    /// <summary>
    /// Replaces the innermost element around the selection that matches <paramref name="selector"/> (a
    /// formula, a note) with <paramref name="html"/>, sanitised like any insertion, as one step of the
    /// history. The selection kept while a dialog was open counts. Returns whether such an element was
    /// found; in the source face nothing changes and the result is false.
    /// </summary>
    public Task<bool> ReplaceClosestAsync(string selector, string html) => _editor.ReplaceClosestAsync(selector, html);

    /// <summary>
    /// The content before and after the caret (the start of the selection, or of the one kept while a dialog
    /// was open), each as balanced, sanitised HTML: an element the caret sits in ends in the first part and
    /// starts again in the second, as when a paragraph is split in two. The value is left as it is. In the
    /// source face, the whole value comes first and the second part is empty.
    /// </summary>
    public Task<OmniHtmlCaretSplit> GetHtmlAroundCaretAsync() => _editor.GetHtmlAroundCaretAsync();

    /// <summary>The text of the selection (or of the one kept while a dialog was open); empty for a caret or in the source face.</summary>
    public Task<string> GetSelectedTextAsync() => _editor.GetSelectedTextAsync();

    /// <summary>
    /// Types <paramref name="text"/> over the selection as plain text, never markup, as one step of the
    /// history: how a command rewrites the selected words. Visual face only.
    /// </summary>
    public Task InsertTextAsync(string text) => _editor.InsertTextAsync(text);
}

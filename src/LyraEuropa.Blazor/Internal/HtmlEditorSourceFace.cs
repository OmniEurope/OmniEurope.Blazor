using System.Net;
using System.Text.Json;


namespace LyraEuropa.Blazor.Components;

/// <summary>
/// The source face of a <see cref="LyraHtmlEditor"/>: its built-in actions written as tags around the
/// selection of the text area, through <c>wrapTextSelection</c> and <c>restoreTextSelection</c> of the
/// interop module. Every result goes through the editor's sanitiser and history.
/// </summary>
internal sealed class HtmlEditorSourceFace(IHtmlEditorHost owner, IJSRuntime javaScript)
{
    private const string InteropModulePath = LyraModules.Interop;

    private readonly HtmlEditorPreview _preview = new();
    private const int QuietMilliseconds = 150;

    /// <summary>The markup under the text area: the value sanitised, again only when it or the policy changed.</summary>
    internal string PreviewOf(string? value, LyraHtmlSanitizerPolicy? policy, bool isSanitized) => _preview.Of(value, policy, isSanitized);

    /// <summary>Has the script raise one input event, with the final text, once the typing paused (see <c>holdInputBursts</c>); idempotent per text area.</summary>
    internal async Task WatchInputAsync()
    {
        // A locked editor takes no input: nothing to keep from the page.
        if (owner.IsLocked)
        {
            return;
        }

        await using var module = await LyraScriptModule.ImportAsync(javaScript, InteropModulePath);
        await module.InvokeVoidAsync("holdInputBursts", owner.SourceElement, QuietMilliseconds);
    }

    /// <summary>Commits the text a burst of input left held in the script, so whatever acts next acts on what was typed.</summary>
    internal async Task FlushInputAsync()
    {
        if (owner.CurrentMode != LyraHtmlEditorMode.Source || owner.IsLocked)
        {
            return;
        }

        await using var module = await LyraScriptModule.ImportAsync(javaScript, InteropModulePath);
        if (await module.InvokeAsync<string?>("takeHeldInput", owner.SourceElement) is { } text)
        {
            await owner.CommitAsync(owner.Clean(text));
        }
    }

    private const string TableSource =
        "<table><tbody><tr><td></td><td></td><td></td></tr><tr><td></td><td></td><td></td></tr><tr><td></td><td></td><td></td></tr></tbody></table>";

    /// <summary>The tags each plain action writes around the selection.</summary>
    private static readonly Dictionary<LyraHtmlEditorAction, (string Prefix, string Suffix)> Wraps = new()
    {
        [LyraHtmlEditorAction.Bold] = ("<strong>", "</strong>"),
        [LyraHtmlEditorAction.Italic] = ("<em>", "</em>"),
        [LyraHtmlEditorAction.Underline] = ("<u>", "</u>"),
        [LyraHtmlEditorAction.Strikethrough] = ("<s>", "</s>"),
        [LyraHtmlEditorAction.Highlight] = ("<mark>", "</mark>"),
        [LyraHtmlEditorAction.Subscript] = ("<sub>", "</sub>"),
        [LyraHtmlEditorAction.Superscript] = ("<sup>", "</sup>"),
        [LyraHtmlEditorAction.InlineCode] = ("<code>", "</code>"),
        [LyraHtmlEditorAction.CodeBlock] = ("<pre>", "</pre>"),
        [LyraHtmlEditorAction.Quote] = ("<blockquote>", "</blockquote>"),
        [LyraHtmlEditorAction.Indent] = ("<blockquote>", "</blockquote>"),
        [LyraHtmlEditorAction.BulletList] = ("<ul><li>", "</li></ul>"),
        [LyraHtmlEditorAction.NumberedList] = ("<ol><li>", "</li></ol>"),
        [LyraHtmlEditorAction.AlignLeft] = ("<p>", "</p>"),
        [LyraHtmlEditorAction.AlignCenter] = ("<p class=\"lyra-align-center\">", "</p>"),
        [LyraHtmlEditorAction.AlignRight] = ("<p class=\"lyra-align-end\">", "</p>"),
        [LyraHtmlEditorAction.AlignJustify] = ("<p class=\"lyra-align-justify\">", "</p>"),
        [LyraHtmlEditorAction.InsertTable] = (TableSource, string.Empty),
    };

    /// <summary>Runs a built-in action on the text area; an action the source face cannot write does nothing.</summary>
    internal Task ExecuteAsync(LyraHtmlEditorAction action, string? argument)
    {
        if (Wraps.TryGetValue(action, out var wrap))
        {
            return WrapSelectionAsync(wrap.Prefix, wrap.Suffix);
        }

        return action switch
        {
            LyraHtmlEditorAction.Outdent => ApplyAsync(Unquote),
            LyraHtmlEditorAction.BlockFormat => WrapBlockAsync(argument),
            LyraHtmlEditorAction.FontSize when argument is "small" or "large" or "xlarge" =>
                WrapSelectionAsync($"<span class=\"lyra-font-size-{argument}\">", "</span>"),
            LyraHtmlEditorAction.Link when !string.IsNullOrEmpty(argument) =>
                WrapSelectionAsync($"<a href=\"{WebUtility.HtmlEncode(argument)}\">", "</a>"),
            _ => Task.CompletedTask
        };
    }

    /// <summary>A block format the toolbar offers, else a paragraph.</summary>
    private Task WrapBlockAsync(string? argument)
    {
        var tag = HtmlEditorToolbar.BlockFormats.Any(format => format.Value == argument) ? argument! : "p";
        return WrapSelectionAsync($"<{tag}>", $"</{tag}>");
    }

    /// <summary>The text without the quote that wraps all of it, or unchanged.</summary>
    private static string Unquote(string value) =>
        value.StartsWith("<blockquote>", StringComparison.OrdinalIgnoreCase) && value.EndsWith("</blockquote>", StringComparison.OrdinalIgnoreCase)
            ? value[12..^13]
            : value;

    /// <summary>
    /// Writes the prefix and the suffix around the selection of the text area, commits the sanitised
    /// text, then selects again what was selected once the editor has rendered it. Its callers
    /// (RunBuiltInAsync, InsertHtmlAsync and the character panel through RunBuiltInAsync) refuse a locked editor.
    /// </summary>
    internal async Task WrapSelectionAsync(string prefix, string suffix)
    {
        await FlushInputAsync();
        await using var module = await LyraScriptModule.ImportAsync(javaScript, InteropModulePath);
        var result = await module.InvokeAsync<JsonElement>("wrapTextSelection", owner.SourceElement, prefix, suffix);
        var value = result.GetProperty("value").GetString() ?? string.Empty;
        var start = result.GetProperty("selectionStart").GetInt32();
        var end = result.GetProperty("selectionEnd").GetInt32();
        var before = owner.EditorValue;
        await owner.CommitAsync(owner.Clean(value));
        await owner.RenderAsync();
        await module.InvokeVoidAsync("restoreTextSelection", owner.SourceElement, start, end);
        if (!string.Equals(before, owner.EditorValue, StringComparison.Ordinal))
        {
            await module.InvokeVoidAsync("announceEdit", owner.SourceElement);
        }
    }

    /// <summary>
    /// Counts the text area as unsaved input for the automatic reload of the update banner: what .NET writes in it
    /// (undo, redo, a command of the host) raises no input event. Rendered first, so the text area holds the new text.
    /// </summary>
    internal async Task AnnounceEditAsync()
    {
        await owner.RenderAsync();
        _ = await ScriptCall.RunAsync(async () =>
        {
            await using var module = await LyraScriptModule.ImportAsync(javaScript, InteropModulePath);
            await module.InvokeVoidAsync("announceEdit", owner.SourceElement);
        });
    }

    // Reached through ExecuteAsync only, which LyraHtmlEditor.RunBuiltInAsync calls when it is not locked.
    private async Task ApplyAsync(Func<string, string> transform)
    {
        var before = owner.EditorValue;
        await owner.CommitAsync(owner.Clean(transform(owner.CurrentHtml)));
        if (!string.Equals(before, owner.EditorValue, StringComparison.Ordinal))
        {
            await AnnounceEditAsync();
        }
    }
}

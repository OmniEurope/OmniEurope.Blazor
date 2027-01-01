using System.Diagnostics.CodeAnalysis;
using System.Net;
using System.Text.Json;


namespace LyraEuropa.Blazor.Components;

/// <summary>
/// The source face of a <see cref="LyraHtmlEditor"/>: its built-in actions written as tags around the
/// selection of the text area, through <c>wrapTextSelection</c> and <c>restoreTextSelection</c> of the
/// interop module. Every result goes through the editor's sanitiser and history.
/// </summary>
/// <param name="owner">The editor.</param>
/// <param name="javaScript">The runtime the script is imported through.</param>
/// <param name="valueName">The name of the parameter that holds the text, as the warning of a dropped text writes it.</param>
internal sealed class HtmlEditorSourceFace(IHtmlEditorHost owner, IJSRuntime javaScript, string valueName)
{
    private const string InteropModulePath = LyraModules.Interop;

    private readonly HtmlEditorPreview _preview = new();
    private const int QuietMilliseconds = 150;
    private IJSObjectReference? _module;
    private string? _received;
    // What Blazor knows the text area holds.
    private string? _drawn;
    // The value of the page that answers what the reader typed, until something else is typed or shown.
    private string? _answer;
    // Set when the page showed another text, until the script forgot what was typed over the former one.
    private bool _replaced;

    /// <summary>The markup under the text area: the value sanitised, again only when it or the policy changed.</summary>
    internal string PreviewOf(string? value, LyraHtmlSanitizerPolicy? policy, bool isSanitized) => _preview.Of(value, policy, isSanitized);

    /// <summary>
    /// The text to draw in the text area. While the page answers what the reader typed, the one already there: only the script
    /// knows whether the reader typed since, and it shows the answer itself (<see cref="ShowAnswerAsync"/>).
    /// </summary>
    internal string? Text
    {
        get
        {
            if (_answer is null || owner.IsLocked || !string.Equals(_answer, owner.EditorValue, StringComparison.Ordinal))
            {
                (_answer, _drawn) = (null, owner.EditorValue);
            }

            return _drawn;
        }
    }

    /// <summary>The number of texts the page showed one after the other: what is typed belongs to the one it was typed on.</summary>
    internal int Shown { get; private set; }

    /// <summary>The page gave a value: an answer to what was typed, or another text, which the next render draws.</summary>
    internal void Follow(bool answer)
    {
        if (answer)
        {
            _answer = owner.EditorValue;
        }
        else if (owner.CurrentMode == LyraHtmlEditorMode.Source)
        {
            Shown++;
            _answer = null;
            _received = null;
            _replaced = true;
            owner.Late.Shown();
        }
    }

    /// <summary>Has the script take in a value the page gave, then watch the text area. Called after each render of the source face.</summary>
    internal async Task SyncAsync()
    {
        if (_replaced)
        {
            _replaced = false;
            if (await ModuleAsync() is { } module && await module.InvokeAsync<bool>("dropFormerInput", owner.SourceElement))
            {
                owner.Late.Refuse(valueName, owner.Logger);
            }
        }

        if (owner.Late.ToShow)
        {
            await owner.Late.ShowAsync(ShowAnswerAsync);
        }

        await WatchInputAsync();
    }

    /// <summary>Has the script raise one input event, with the final text, once the typing paused (see <c>holdInputBursts</c>); idempotent per text area.</summary>
    private async Task WatchInputAsync()
    {
        // A locked editor takes no input: nothing to keep from the page.
        if (owner.IsLocked)
        {
            return;
        }

        if (await ModuleAsync() is { } module)
        {
            await module.InvokeVoidAsync("holdInputBursts", owner.SourceElement, QuietMilliseconds, owner.SourceElement.Id);
        }
    }

    /// <summary>
    /// The script, kept from the first render on: at the removal of the editor the held text is then asked for
    /// without waiting for an import. Null once the editor is disposed.
    /// </summary>
    private async Task<IJSObjectReference?> ModuleAsync()
    {
        if (_module is not null)
        {
            return owner.IsDisposed ? null : _module;
        }

        var module = await LyraScriptModule.ImportAsync(javaScript, InteropModulePath, () => owner.IsDisposed);
        if (_module is null)
        {
            _module = module;
        }
        else if (module is not null)
        {
            // Another render imported it meanwhile: keep that one.
            await module.DisposeAsync();
        }

        // Removed during that release, the editor released the script itself.
        return owner.IsDisposed ? null : _module;
    }

    // The script raises the answer as an input event once it shows it, so that Blazor knows what the text area holds.
    private async Task ShowAnswerAsync(string? answered)
    {
        if (answered is not null && await ModuleAsync() is { } module)
        {
            await module.InvokeVoidAsync("answerInput", owner.SourceElement, owner.EditorValue ?? string.Empty, answered, QuietMilliseconds);
        }
    }

    /// <summary>Takes the text of an input event of the text area; ignored once a lock is complete.</summary>
    /// <param name="shown"><see cref="Shown"/> as the text was typed: over a text the page has replaced since, it is refused.</param>
    /// <param name="text">The text.</param>
    internal Task TakeInputAsync(int shown, string? text)
    {
        if (shown != Shown)
        {
            owner.Late.Refuse(valueName, owner.Logger);
            return Task.CompletedTask;
        }

        (_received, _drawn, _answer) = (text, text, null);
        if (SameLines(text, owner.EditorValue))
        {
            owner.Late.Seen(text);
            return Task.CompletedTask;
        }

        return owner.TakesInput ? owner.CommitAsync(owner.Clean(text), text) : Task.CompletedTask;
    }

    // A text area writes every end of line as \n: the value of the page, shown and sent back, is no edit.
    private static bool SameLines([NotNullWhen(true)] string? text, string? value) =>
        text is not null && value is not null && string.Equals(text.ReplaceLineEndings("\n"), value.ReplaceLineEndings("\n"), StringComparison.Ordinal);

    /// <summary>Commits the text a burst of input left held in the script, so whatever acts next acts on what was typed.</summary>
    internal async Task FlushInputAsync()
    {
        if (owner.CurrentMode != LyraHtmlEditorMode.Source || !owner.TakesInput)
        {
            return;
        }

        var shown = Shown;
        if (await ModuleAsync() is not { } module || await TakeHeldAsync(module) is not { } text)
        {
            return;
        }

        if (shown == Shown)
        {
            await owner.CommitAsync(owner.Clean(text), text);
        }
        else
        {
            owner.Late.Refuse(valueName, owner.Logger);
        }
    }

    /// <summary>
    /// At the removal of the editor: commits the text the script still held, then releases the script. A lost circuit
    /// is ignored: the text went with the page. The disposal of the editor sets the limit: a text given later is still taken.
    /// </summary>
    internal async Task ReleaseAsync()
    {
        if (_module is null)
        {
            return;
        }

        try
        {
            string? text = null;
            if (owner.CurrentMode == LyraHtmlEditorMode.Source && owner.TakesInput)
            {
                _ = await ScriptCall.ReleaseToEndAsync(async () => text = await TakeHeldAsync(_module));
            }

            if (text is not null)
            {
                await LateInput.GuardAsync(owner.Logger, () => owner.CommitAsync(owner.Clean(text), text));
            }
        }
        finally
        {
            _ = await ScriptCall.ReleaseToEndAsync(() => _module.DisposeAsync().AsTask());
        }
    }

    // The key is the id Blazor gave the text area at its render: it still names it once it left the page.
    // The script also gives the last text it raised, whose event may have been lost: it is new only when it was not received.
    private async Task<string?> TakeHeldAsync(IJSObjectReference module)
    {
        var text = await module.InvokeAsync<string?>("takeHeldInput", owner.SourceElement, owner.SourceElement.Id);
        return string.Equals(text, _received, StringComparison.Ordinal) ? null : text;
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

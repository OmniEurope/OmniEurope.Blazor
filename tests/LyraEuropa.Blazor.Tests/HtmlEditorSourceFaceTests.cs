using System.Text.Json;
using Bunit;
using LyraEuropa.Blazor.Components;

namespace LyraEuropa.Blazor.Tests;

/// <summary>
/// The source face of the HTML editor: the tags each built-in action writes around the selection of the
/// text area, the actions it transforms itself and those it cannot write.
/// </summary>
public sealed class HtmlEditorSourceFaceTests : LyraBunitContext
{
    private readonly BunitJSModuleInterop _module;
    private readonly string _bound = "<p>texte</p>";

    public HtmlEditorSourceFaceTests()
    {
        _module = JSInterop.SetupModule(LyraModules.Interop);
        _module.SetupVoid("restoreTextSelection", _ => true).SetVoidResult();
        Answer("<p>texte</p>");
    }

    private void Answer(string? value)
    {
        var json = JsonSerializer.Serialize(new { value, selectionStart = 0, selectionEnd = 0 });
        _module.Setup<JsonElement>("wrapTextSelection", _ => true).SetResult(JsonDocument.Parse(json).RootElement.Clone());
    }

    private IRenderedComponent<LyraHtmlEditor> RenderSource(string value = "<p>texte</p>") =>
        Render<LyraHtmlEditor>(parameters => parameters
            .Add(editor => editor.Value, value)
            .Add(editor => editor.Mode, LyraHtmlEditorMode.Source)
            .Add(editor => editor.ValueExpression, () => value));

    private (string Prefix, string Suffix)? LastWrap()
    {
        var calls = _module.Invocations["wrapTextSelection"];
        return calls.Count == 0 ? null : ((string)calls[^1].Arguments[1]!, (string)calls[^1].Arguments[2]!);
    }

    /// <summary>
    /// A save answers what the reader typed with the text it stored. The text area keeps what is typed, the script writing
    /// the answer in it; when the page locks the editor with that answer, the text area is drawn with it at once.
    /// </summary>
    [Theory]
    [InlineData(false, "<p>typed</p>")]
    [InlineData(true, "<p>Typed</p>")]
    public void AnAnswerGivenWithALock_IsDrawnInTheTextArea(bool locks, string drawn)
    {
        var value = "<p>a</p>";
        var editor = this.RenderHtmlEditor(value, parameters => parameters.Add(component => component.Mode, LyraHtmlEditorMode.Source),
            changed => value = changed);
        editor.Find("textarea").Input("<p>typed</p>");

        editor.Render(parameters => parameters
            .Add(component => component.Value, "<p>Typed</p>")
            .Add(component => component.ReadOnly, locks));

        Assert.Equal(drawn, editor.Find("textarea").GetAttribute("value"));
    }

    /// <summary>
    /// A store that keeps no value for a text of blank lines answers the save with null: the script is told to show an empty
    /// text in the place of those lines.
    /// </summary>
    [Fact]
    public void BlankLines_AnsweredByNoValue_AreShownAsAnEmptyText()
    {
        var value = "<p>a</p>";
        var editor = this.RenderHtmlEditor(value, parameters => parameters.Add(component => component.Mode, LyraHtmlEditorMode.Source),
            changed => value = changed);
        editor.Find("textarea").Input("\n\n");

        editor.Render(parameters => parameters.Add(component => component.Value, null));

        var answer = Assert.Single(_module.Invocations["answerInput"]);
        Assert.Equal(string.Empty, answer.Arguments[1]);
        Assert.Equal("\n\n", answer.Arguments[2]);
    }

    [Theory]
    [InlineData(LyraHtmlEditorAction.Bold, "<strong>", "</strong>")]
    [InlineData(LyraHtmlEditorAction.Italic, "<em>", "</em>")]
    [InlineData(LyraHtmlEditorAction.Underline, "<u>", "</u>")]
    [InlineData(LyraHtmlEditorAction.Strikethrough, "<s>", "</s>")]
    [InlineData(LyraHtmlEditorAction.Highlight, "<mark>", "</mark>")]
    [InlineData(LyraHtmlEditorAction.Subscript, "<sub>", "</sub>")]
    [InlineData(LyraHtmlEditorAction.Superscript, "<sup>", "</sup>")]
    [InlineData(LyraHtmlEditorAction.InlineCode, "<code>", "</code>")]
    [InlineData(LyraHtmlEditorAction.CodeBlock, "<pre>", "</pre>")]
    [InlineData(LyraHtmlEditorAction.Quote, "<blockquote>", "</blockquote>")]
    [InlineData(LyraHtmlEditorAction.Indent, "<blockquote>", "</blockquote>")]
    [InlineData(LyraHtmlEditorAction.BulletList, "<ul><li>", "</li></ul>")]
    [InlineData(LyraHtmlEditorAction.NumberedList, "<ol><li>", "</li></ol>")]
    [InlineData(LyraHtmlEditorAction.AlignLeft, "<p>", "</p>")]
    [InlineData(LyraHtmlEditorAction.AlignCenter, "<p class=\"lyra-align-center\">", "</p>")]
    [InlineData(LyraHtmlEditorAction.AlignRight, "<p class=\"lyra-align-end\">", "</p>")]
    [InlineData(LyraHtmlEditorAction.AlignJustify, "<p class=\"lyra-align-justify\">", "</p>")]
    public async Task PlainAction_WrapsTheSelectionInItsTags(LyraHtmlEditorAction action, string prefix, string suffix)
    {
        var editor = RenderSource();

        await editor.InvokeAsync(() => editor.Instance.RunBuiltInAsync(action, null));

        Assert.Equal((prefix, suffix), LastWrap());
        Assert.Single(_module.Invocations["restoreTextSelection"]);
    }

    [Fact]
    public async Task InsertTable_WritesAThreeByThreeTableAtTheCaret()
    {
        var editor = RenderSource();

        await editor.InvokeAsync(() => editor.Instance.RunBuiltInAsync(LyraHtmlEditorAction.InsertTable, null));

        var (prefix, suffix) = LastWrap()!.Value;
        Assert.Equal(9, prefix.Split("<td>").Length - 1);
        Assert.Equal(string.Empty, suffix);
    }

    [Theory]
    [InlineData("h2", "<h2>", "</h2>")]
    [InlineData("script", "<p>", "</p>")]
    [InlineData(null, "<p>", "</p>")]
    public async Task BlockFormat_WritesAnOfferedFormat_ElseAParagraph(string? argument, string prefix, string suffix)
    {
        var editor = RenderSource();

        await editor.InvokeAsync(() => editor.Instance.RunBuiltInAsync(LyraHtmlEditorAction.BlockFormat, argument));

        Assert.Equal((prefix, suffix), LastWrap());
    }

    [Theory]
    [InlineData("small")]
    [InlineData("large")]
    [InlineData("xlarge")]
    public async Task FontSize_WritesItsSpan(string size)
    {
        var editor = RenderSource();

        await editor.InvokeAsync(() => editor.Instance.RunBuiltInAsync(LyraHtmlEditorAction.FontSize, size));

        Assert.Equal(($"<span class=\"lyra-font-size-{size}\">", "</span>"), LastWrap());
    }

    [Theory]
    [InlineData(LyraHtmlEditorAction.FontSize, "huge")]
    [InlineData(LyraHtmlEditorAction.FontSize, null)]
    [InlineData(LyraHtmlEditorAction.Link, "")]
    [InlineData(LyraHtmlEditorAction.Unlink, null)]
    [InlineData(LyraHtmlEditorAction.ClearFormatting, null)]
    public async Task ActionTheSourceFaceCannotWrite_DoesNothing(LyraHtmlEditorAction action, string? argument)
    {
        var editor = RenderSource();

        await editor.InvokeAsync(() => editor.Instance.RunBuiltInAsync(action, argument));

        Assert.Null(LastWrap());
        Assert.Equal("<p>texte</p>", editor.Instance.Value);
    }

    [Fact]
    public async Task Link_WritesAnEncodedHref()
    {
        var editor = RenderSource();

        await editor.InvokeAsync(() => editor.Instance.RunBuiltInAsync(LyraHtmlEditorAction.Link, "https://exemple.test/?a=1&b=\"2\""));

        Assert.Equal(("<a href=\"https://exemple.test/?a=1&amp;b=&quot;2&quot;\">", "</a>"), LastWrap());
    }

    [Theory]
    [InlineData("<blockquote><p>cité</p></blockquote>", "<p>cité</p>")]
    [InlineData("<BLOCKQUOTE><p>cité</p></BLOCKQUOTE>", "<p>cité</p>")]
    [InlineData("<p>libre</p>", "<p>libre</p>")]
    [InlineData("<blockquote><p>ouvert</p>", "<blockquote><p>ouvert</p></blockquote>")]
    public async Task Outdent_RemovesTheQuoteAroundTheWholeText_Only(string value, string expected)
    {
        string? changed = null;
        var editor = Render<LyraHtmlEditor>(parameters => parameters
            .Add(component => component.Value, value)
            .Add(component => component.Mode, LyraHtmlEditorMode.Source)
            .Add(component => component.ValueChanged, html => changed = html)
            .Add(component => component.ValueExpression, () => value));

        await editor.InvokeAsync(() => editor.Instance.RunBuiltInAsync(LyraHtmlEditorAction.Outdent, null));

        Assert.Equal(expected, changed ?? editor.Instance.Value);
        Assert.Null(LastWrap());
    }

    [Fact]
    public async Task Wrap_CommitsTheTextTheScriptReturns_AndAnEmptyAnswerEmptiesIt()
    {
        string? changed = null;
        var editor = Render<LyraHtmlEditor>(parameters => parameters
            .Add(component => component.Value, "<p>texte</p>")
            .Add(component => component.Mode, LyraHtmlEditorMode.Source)
            .Add(component => component.ValueChanged, html => changed = html)
            .Add(component => component.ValueExpression, () => _bound));

        Answer("<p><strong>texte</strong></p>");
        await editor.InvokeAsync(() => editor.Instance.RunBuiltInAsync(LyraHtmlEditorAction.Bold, null));
        Assert.Equal("<p><strong>texte</strong></p>", changed);

        Answer(null);
        await editor.InvokeAsync(() => editor.Instance.RunBuiltInAsync(LyraHtmlEditorAction.Italic, null));
        Assert.Equal(string.Empty, changed);
    }

    private int Announced => _module.Invocations["announceEdit"].Count;

    private IRenderedComponent<LyraHtmlEditor> RenderBoundSource(string value)
    {
        _module.SetupVoid("announceEdit", _ => true).SetVoidResult();
        return Render<LyraHtmlEditor>(parameters => parameters
            .Add(editor => editor.Mode, LyraHtmlEditorMode.Source)
            .BindValue(() => value, updated => value = updated));
    }

    [Fact]
    public async Task ToolbarUndoAndRedo_AnnounceTheirChangeAsUnsavedInput_AndNothingWhenTheTextStays()
    {
        var editor = RenderBoundSource("<p>texte</p>");
        Assert.Equal(0, Announced);

        await editor.InvokeAsync(() => editor.Instance.RunBuiltInAsync(LyraHtmlEditorAction.Undo, null));
        await editor.InvokeAsync(() => editor.Instance.RunBuiltInAsync(LyraHtmlEditorAction.Bold, null));
        Assert.Equal(0, Announced);

        Answer("<p><strong>texte</strong></p>");
        await editor.InvokeAsync(() => editor.Instance.RunBuiltInAsync(LyraHtmlEditorAction.Bold, null));
        Assert.Equal(1, Announced);

        await editor.InvokeAsync(() => editor.Instance.RunBuiltInAsync(LyraHtmlEditorAction.Undo, null));
        Assert.Equal(2, Announced);

        await editor.InvokeAsync(() => editor.Instance.RunBuiltInAsync(LyraHtmlEditorAction.Redo, null));
        Assert.Equal(3, Announced);
        Assert.Equal("<p><strong>texte</strong></p>", editor.Instance.Value);
    }

    [Fact]
    public async Task OutdentAndAValueSetByACommand_AnnounceTheirChange_AndNothingWhenTheTextStays()
    {
        var editor = RenderBoundSource("<blockquote><p>cité</p></blockquote>");

        await editor.InvokeAsync(() => editor.Instance.RunBuiltInAsync(LyraHtmlEditorAction.Outdent, null));
        Assert.Equal(1, Announced);
        await editor.InvokeAsync(() => editor.Instance.RunBuiltInAsync(LyraHtmlEditorAction.Outdent, null));
        Assert.Equal(1, Announced);

        await editor.InvokeAsync(() => editor.Instance.ReplaceHtmlAsync("<p>neuf</p>"));
        Assert.Equal(2, Announced);
        await editor.InvokeAsync(() => editor.Instance.ReplaceHtmlAsync("<p>neuf</p>"));
        Assert.Equal(2, Announced);
    }
}

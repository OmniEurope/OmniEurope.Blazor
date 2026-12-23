using Bunit;
using LyraEuropa.Blazor.Components;
using Microsoft.JSInterop;

namespace LyraEuropa.Blazor.Tests;

/// <summary>
/// The toolbar of the HTML editor (recette R-042 and R-043): the package tooltip on every
/// control with a command's description, the "more" menu that holds the commands placed there and those
/// a row limit moves out of the bar, and the names beside the icons.
/// </summary>
public sealed class HtmlEditorToolbarOverflowTests : LyraBunitContext
{
    private static readonly LyraHtmlEditorCommand Article = LyraHtmlEditorCommand.Create("article", "Article", _ => Task.CompletedTask, LyraIconName.FileDoc)
        with { Description = "Insère un article numéroté" };

    private IRenderedComponent<LyraHtmlEditor> Editor(IReadOnlyList<LyraHtmlEditorCommand> commands, int? rows = null, bool labels = false)
    {
        return this.RenderHtmlEditor("<p>Texte</p>", parameters => parameters
            .Add(component => component.Mode, LyraHtmlEditorMode.Source)
            .Add(component => component.Commands, commands)
            .Add(component => component.ToolbarRows, rows)
            .Add(component => component.ToolbarLabels, labels));
    }

    [Fact]
    public void EveryControl_CarriesThePackageTooltip_WithTheDescriptionOnItsSecondLine()
    {
        var editor = Editor([LyraHtmlEditorCommands.Bold, Article, LyraHtmlEditorCommands.ChangeCase]);

        var article = editor.Find("button[data-command=article]");
        Assert.Equal("Article\nInsère un article numéroté", article.GetAttribute("data-lyra-tip"));
        Assert.Equal("Insère un article numéroté", article.GetAttribute("aria-description"));
        Assert.Equal("Article", article.GetAttribute("aria-label"));
        var bold = editor.Find("button[data-command=bold]");
        Assert.Equal("Gras", bold.GetAttribute("data-lyra-tip"));
        Assert.False(bold.HasAttribute("aria-description"));
        // No native title left: the browser's slow box would show beside the package one.
        Assert.Empty(editor.FindAll(".lyra-html-editor__toolbar [data-command][title]"));
        Assert.NotNull(editor.Find("select[data-command=change-case]").GetAttribute("data-lyra-tip"));
        Assert.Contains(JSInterop.Invocations, invocation => invocation.Identifier == "installPackageTooltips");
    }

    [Fact]
    public void ACommandPlacedInTheMenu_LeavesTheBar_AndRunsFromTheMenu()
    {
        var ran = 0;
        var placed = LyraHtmlEditorCommand.Create("placed", "Placé", _ => { ran++; return Task.CompletedTask; }) with { Overflow = true };
        var editor = Editor([LyraHtmlEditorCommands.Bold, placed]);

        Assert.Empty(editor.FindAll(".lyra-html-editor__group [data-command=placed]"));
        Assert.Equal("1", editor.Find(".lyra-html-editor__more").GetAttribute("data-lyra-fixed"));
        editor.Find(".lyra-html-editor__more .lyra-overflow-menu__trigger").Click();
        editor.Find("[role=menuitem][data-command=placed]").Click();

        editor.WaitForAssertion(() => Assert.Equal(1, ran));
    }

    [Fact]
    public async Task ARowLimit_AsksTheScriptToFitTheBar_AndListsWhatItMovedInTheMenu()
    {
        var editor = Editor(LyraHtmlEditorCommands.Default, rows: 1);

        var fit = Assert.Single(JSInterop.Invocations, invocation => invocation.Identifier == "fitToolbar");
        Assert.Equal(1, fit.Arguments[1]);
        Assert.Equal("0", editor.Find(".lyra-html-editor__more").GetAttribute("data-lyra-fixed"));

        // The script reports the buttons it hid: the menu lists them, the bar keeps rendering them.
        var bridge = (DotNetObjectReference<HtmlEditorToolbarFit>)fit.Arguments[2]!;
        await editor.InvokeAsync(() => bridge.Value.OnToolbarOverflow(["undo", "redo"]));
        editor.Find(".lyra-html-editor__more .lyra-overflow-menu__trigger").Click();

        Assert.Equal(["undo", "redo"], editor.FindAll("[role=menuitem]").Select(item => item.GetAttribute("data-command")));
        Assert.NotNull(editor.Find(".lyra-html-editor__group button[data-command=undo]"));
    }

    [Fact]
    public void WithoutALimit_NorACommandInTheMenu_TheBarHasNoMoreMenu_AndNamesShowOnlyWhenAsked()
    {
        var plain = Editor([LyraHtmlEditorCommands.Bold]);
        Assert.Empty(plain.FindAll(".lyra-html-editor__more"));
        Assert.Empty(plain.FindAll(".lyra-html-editor__tool-label"));
        Assert.DoesNotContain(JSInterop.Invocations, invocation => invocation.Identifier == "fitToolbar");

        var labelled = Editor([LyraHtmlEditorCommands.Bold], labels: true);
        Assert.Equal("Gras", labelled.Find(".lyra-html-editor__tool-label").TextContent);
        Assert.Contains("lyra-html-editor__toolbar--labels", labelled.Find(".lyra-html-editor__toolbar").ClassList);
    }
}

using Bunit;
using LyraEuropa.Blazor.Components;

namespace LyraEuropa.Blazor.Tests;

/// <summary>
/// The clipboard, paragraph and table actions of <see cref="LyraHtmlEditor"/>: when .NET enables
/// them, what it asks the surface to do, and what it keeps of the result. The table editing itself
/// runs in <c>lyra-html-editor.js</c> and is exercised in a browser.
/// </summary>
public sealed class HtmlEditorTableAndClipboardTests : LyraBunitContext
{
    private const string ModulePath = LyraModules.HtmlEditor;

    private static readonly string[] TableCommandNames =
        ["add-row-above", "add-row-below", "delete-row", "add-column-before", "add-column-after", "delete-column", "merge-cell-right", "merge-cell-down", "split-cell"];

    [Fact]
    public async Task TableCommands_AreEnabledOnlyWithTheCaretInACell_AndRunInTheSurface()
    {
        var module = JSInterop.SetupModule(ModulePath);
        module.Setup<string?>("exec", invocation => Equals(invocation.Arguments[1], "addrowbelow"))
            .SetResult("<table><tbody><tr><td>A</td></tr><tr><td onclick=\"x()\"><br></td></tr></tbody></table>");
        var value = "<table><tbody><tr><td>A</td></tr></tbody></table>";
        var editor = Render<LyraHtmlEditor>(parameters => parameters
            .BindValue(() => value, updated => value = updated)
            .Add(component => component.Commands, LyraHtmlEditorCommands.Table));

        Assert.All(TableCommandNames, name => Assert.True(editor.Find($"button[data-command={name}]").HasAttribute("disabled")));
        Assert.False(editor.Find("button[data-command=insert-table]").HasAttribute("disabled"));

        await editor.InvokeAsync(() => new HtmlEditorInteropBridge(editor.Instance).OnVisualState("intable|p|left|normal"));

        Assert.All(TableCommandNames, name => Assert.False(editor.Find($"button[data-command={name}]").HasAttribute("disabled")));
        Assert.Null(editor.Find("button[data-command=delete-row]").GetAttribute("aria-pressed"));

        editor.Find("button[data-command=add-row-below]").Click();

        Assert.Equal("addrowbelow", Assert.Single(module.Invocations["exec"]).Arguments[1]);
        Assert.Equal("<table><tbody><tr><td>A</td></tr><tr><td><br></td></tr></tbody></table>", value);
    }

    [Fact]
    public void ClipboardAndParagraphCommands_RunInTheVisualFace_AndAreDisabledInTheSourceFace()
    {
        var module = JSInterop.SetupModule(ModulePath);
        module.Setup<string?>("exec", _ => true).SetResult(null);
        LyraHtmlEditorCommand[] commands = [.. LyraHtmlEditorCommands.Clipboard, LyraHtmlEditorCommands.InsertParagraph, LyraHtmlEditorCommands.ToggleSource];
        var editor = this.RenderHtmlEditor("<p>A</p>", parameters => parameters
            .Add(component => component.Commands, commands));

        foreach (var name in new[] { "cut", "copy", "paste", "insert-paragraph" })
        {
            editor.Find($"button[data-command={name}]").Click();
        }

        Assert.Equal(["cut", "copy", "paste", "insertparagraph"], module.Invocations["exec"].Select(invocation => (string)invocation.Arguments[1]!));
        Assert.Equal("Coller", editor.Find("button[data-command=paste]").GetAttribute("aria-label"));
        Assert.Equal("Nouveau paragraphe", editor.Find("button[data-command=insert-paragraph]").GetAttribute("aria-label"));

        editor.Render(parameters => parameters.Add(component => component.Mode, LyraHtmlEditorMode.Source));

        foreach (var name in new[] { "cut", "copy", "paste", "insert-paragraph" })
        {
            Assert.True(editor.Find($"button[data-command={name}]").HasAttribute("disabled"));
        }
    }

    [Fact]
    public void SetCellSpan_PassesItsArgumentToTheSurface()
    {
        var module = JSInterop.SetupModule(ModulePath);
        module.Setup<string?>("exec", _ => true).SetResult("<table><tbody><tr><td colspan=\"2\">A B</td></tr></tbody></table>");
        var value = "<table><tbody><tr><td>A</td><td>B</td></tr></tbody></table>";
        var merge = LyraHtmlEditorCommand.Create("span", "Étendre", context => context.ExecuteAsync(LyraHtmlEditorAction.SetCellSpan, "1x2"));
        var editor = Render<LyraHtmlEditor>(parameters => parameters
            .BindValue(() => value, updated => value = updated)
            .Add(component => component.Commands, [merge]));

        editor.Find("button[data-command=span]").Click();

        var exec = module.Invocations["exec"].Single(invocation => Equals(invocation.Arguments[1], "setcellspan"));
        Assert.Equal("1x2", exec.Arguments[2]);
        Assert.Equal("<table><tbody><tr><td colspan=\"2\">A B</td></tr></tbody></table>", value);
    }

    [Fact]
    public void TheTableToolbar_ListsTheTableActionsInOrder()
    {
        Assert.Equal(
            [
                LyraHtmlEditorAction.InsertTable, LyraHtmlEditorAction.AddRowAbove, LyraHtmlEditorAction.AddRowBelow,
                LyraHtmlEditorAction.DeleteRow, LyraHtmlEditorAction.AddColumnBefore, LyraHtmlEditorAction.AddColumnAfter,
                LyraHtmlEditorAction.DeleteColumn, LyraHtmlEditorAction.MergeCellRight, LyraHtmlEditorAction.MergeCellDown,
                LyraHtmlEditorAction.SplitCell
            ],
            LyraHtmlEditorCommands.Table.Where(command => command.Action != LyraHtmlEditorAction.Separator).Select(command => command.Action));
        Assert.Equal([LyraHtmlEditorAction.Cut, LyraHtmlEditorAction.Copy, LyraHtmlEditorAction.Paste], LyraHtmlEditorCommands.Clipboard.Select(command => command.Action));
    }
}

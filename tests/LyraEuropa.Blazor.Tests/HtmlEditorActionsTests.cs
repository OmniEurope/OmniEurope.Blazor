using System.Text.Json;
using Bunit;
using LyraEuropa.Blazor.Components;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.JSInterop;

namespace LyraEuropa.Blazor.Tests;

/// <summary>
/// The actions LyraHtmlEditor runs itself (history, faces, panels, the link field), each refused while
/// the editor is locked, and its exports and disposal at their edges.
/// </summary>
public sealed class HtmlEditorActionsTests : LyraBunitContext
{
    private const string Start = "<p>Bonjour</p>";
    private readonly string _bound = Start;
    private readonly BunitJSModuleInterop _visual;
    private readonly BunitJSModuleInterop _interop;

    public HtmlEditorActionsTests()
    {
        _visual = JSInterop.SetupModule(LyraModules.HtmlEditor);
        _visual.Mode = JSRuntimeMode.Loose;
        _interop = JSInterop.SetupModule(LyraModules.Interop);
        _interop.SetupVoid("restoreTextSelection", _ => true).SetVoidResult();
        _interop.Setup<JsonElement>("wrapTextSelection", _ => true)
            .SetResult(JsonDocument.Parse("""{"value":"<p>x</p>","selectionStart":0,"selectionEnd":0}""").RootElement.Clone());
    }

    private IRenderedComponent<LyraHtmlEditor> RenderEditor(Action<ComponentParameterCollectionBuilder<LyraHtmlEditor>>? extra = null, List<string>? changes = null) =>
        this.RenderTrackedHtmlEditor(Start, () => _bound, changes, extra);

    /// <summary>Renders the editor as a document: a sheet, its status bar and the document commands.</summary>
    private IRenderedComponent<LyraHtmlEditor> RenderDocumentSheet() =>
        RenderEditor(parameters => parameters
            .Add(editor => editor.Sheet, true)
            .Add(editor => editor.ShowStatusBar, true)
            .Add(editor => editor.Commands, LyraHtmlEditorCommands.Document));

    // Called the way the toolbar calls it, then rendered as an event handler would be.
    private static async Task Run(IRenderedComponent<LyraHtmlEditor> editor, LyraHtmlEditorAction action, string? argument = null)
    {
        await editor.InvokeAsync(() => editor.Instance.RunBuiltInAsync(action, argument));
        editor.Render();
    }

    [Theory]
    [InlineData(LyraHtmlEditorAction.Bold)]
    [InlineData(LyraHtmlEditorAction.Undo)]
    [InlineData(LyraHtmlEditorAction.ToggleSource)]
    public async Task LockedEditor_RunsNoAction(LyraHtmlEditorAction action)
    {
        var modes = new List<LyraHtmlEditorMode>();
        var editor = RenderEditor(parameters => parameters.Add(editor => editor.ReadOnly, true).Add(editor => editor.ModeChanged, mode => modes.Add(mode)));

        await Run(editor, action);

        Assert.Empty(_visual.Invocations["exec"]);
        Assert.Empty(modes);
    }

    [Theory]
    [InlineData(LyraHtmlEditorAction.Custom, null)]
    [InlineData(LyraHtmlEditorAction.Separator, null)]
    [InlineData(LyraHtmlEditorAction.ChangeCase, "shout")]
    [InlineData(LyraHtmlEditorAction.ChangeCase, null)]
    public async Task ActionWithoutWork_DoesNothing(LyraHtmlEditorAction action, string? argument)
    {
        var editor = RenderEditor();

        await Run(editor, action, argument);

        Assert.Empty(_visual.Invocations["exec"]);
    }

    [Theory]
    [InlineData("upper")]
    [InlineData("lower")]
    [InlineData("title")]
    public async Task ChangeCase_WithAKnownCase_RunsInTheSurface(string argument)
    {
        var editor = RenderEditor();

        await Run(editor, LyraHtmlEditorAction.ChangeCase, argument);

        Assert.Equal(argument, Assert.Single(_visual.Invocations["exec"]).Arguments[2]);
    }

    [Fact]
    public async Task ToggleSource_SwitchesEachWay_AndAParentCatchingUpChangesNothing()
    {
        var modes = new List<LyraHtmlEditorMode>();
        var editor = RenderEditor(parameters => parameters.Add(editor => editor.ModeChanged, mode => modes.Add(mode)));

        await Run(editor, LyraHtmlEditorAction.ToggleSource);
        Assert.Contains("lyra-html-editor--source", editor.Find(".lyra-html-editor").ClassList);

        // The parent passes the face it was told of: already shown, nothing switches back.
        editor.Render(parameters => parameters.Add(component => component.Mode, LyraHtmlEditorMode.Source));
        Assert.Contains("lyra-html-editor--source", editor.Find(".lyra-html-editor").ClassList);

        await Run(editor, LyraHtmlEditorAction.ToggleSource);
        Assert.Equal([LyraHtmlEditorMode.Source, LyraHtmlEditorMode.Visual], modes);
        Assert.Contains("lyra-html-editor--visual", editor.Find(".lyra-html-editor").ClassList);
    }

    [Fact]
    public async Task ShowBlocks_OutlinesTheBlocks_OnlyInTheVisualFace()
    {
        var editor = RenderEditor();

        await Run(editor, LyraHtmlEditorAction.ShowBlocks);
        Assert.Contains("lyra-html-editor--show-blocks", editor.Find(".lyra-html-editor").ClassList);

        await Run(editor, LyraHtmlEditorAction.ToggleSource);
        Assert.DoesNotContain("lyra-html-editor--show-blocks", editor.Find(".lyra-html-editor").ClassList);
        await Run(editor, LyraHtmlEditorAction.ToggleSource);
        await Run(editor, LyraHtmlEditorAction.ShowBlocks);
        Assert.DoesNotContain("lyra-html-editor--show-blocks", editor.Find(".lyra-html-editor").ClassList);
    }

    [Fact]
    public async Task Panels_OpenForTheCharactersAndTheTableImport()
    {
        var editor = RenderEditor();

        await Run(editor, LyraHtmlEditorAction.InsertSpecialCharacter, string.Empty);
        Assert.NotEmpty(editor.FindAll(".lyra-html-editor__characters"));

        await Run(editor, LyraHtmlEditorAction.ImportTable);
        Assert.Empty(editor.FindAll(".lyra-html-editor__characters"));
    }

    [Fact]
    public async Task CharacterInTheSourceFace_IsWrittenEncodedAtTheSelection()
    {
        var editor = RenderEditor(parameters => parameters.Add(editor => editor.Mode, LyraHtmlEditorMode.Source));

        await Run(editor, LyraHtmlEditorAction.InsertSpecialCharacter, "<");

        Assert.Equal("&lt;", Assert.Single(_interop.Invocations["wrapTextSelection"]).Arguments[1]);
    }

    [Fact]
    public async Task InsertHtml_IsRefusedLockedOrEmpty_AndWrittenAtTheSelectionInTheSourceFace()
    {
        var locked = RenderEditor(parameters => parameters.Add(editor => editor.Disabled, true));
        await locked.InvokeAsync(() => locked.Instance.InsertHtmlAsync("<b>x</b>"));
        var empty = RenderEditor();
        await empty.InvokeAsync(() => empty.Instance.InsertHtmlAsync(string.Empty));
        Assert.Empty(_visual.Invocations["exec"]);

        var source = RenderEditor(parameters => parameters.Add(editor => editor.Mode, LyraHtmlEditorMode.Source));
        await source.InvokeAsync(() => source.Instance.InsertHtmlAsync("<strong>x</strong><script>y</script>"));

        Assert.Equal("<strong>x</strong>", Assert.Single(_interop.Invocations["wrapTextSelection"]).Arguments[1]);
    }

    [Fact]
    public async Task LockedEditor_RefusesHistoryAndReplacement()
    {
        var changes = new List<string>();
        var editor = RenderEditor(parameters => parameters.Add(editor => editor.ReadOnly, true), changes);

        await editor.InvokeAsync(editor.Instance.UndoAsync);
        await editor.InvokeAsync(editor.Instance.RedoAsync);
        await editor.InvokeAsync(() => editor.Instance.ReplaceHtmlAsync("<p>autre</p>"));
        await editor.InvokeAsync(editor.Instance.OpenLinkAsync);
        editor.Render();

        Assert.Empty(changes);
        Assert.Empty(editor.FindAll(".lyra-html-editor__link"));
    }

    [Fact]
    public async Task HistoryOfAnEmptyValue_UndoesBackToEmpty()
    {
        var changes = new List<string>();
        var editor = this.RenderTrackedHtmlEditor(null, () => _bound, changes, parameters => parameters
            .Add(editor => editor.Mode, LyraHtmlEditorMode.Source));

        editor.Find("textarea").Input("<p>un</p>");
        await editor.InvokeAsync(editor.Instance.UndoAsync);
        await editor.InvokeAsync(editor.Instance.RedoAsync);

        Assert.Equal(["<p>un</p>", string.Empty, "<p>un</p>"], changes);
    }

    [Fact]
    public void InputOfALockedSourceFace_IsIgnored()
    {
        var changes = new List<string>();
        var editor = RenderEditor(parameters => parameters.Add(editor => editor.Mode, LyraHtmlEditorMode.Source).Add(editor => editor.ReadOnly, true), changes);

        editor.Find("textarea").Input("<p>autre</p>");

        Assert.Empty(changes);
    }

    [Fact]
    public async Task LinkField_EmptyClosesIt_EscapeClosesIt_OtherKeysLeaveIt()
    {
        var editor = RenderEditor();
        await editor.InvokeAsync(editor.Instance.OpenLinkAsync);
        editor.Render();

        editor.Find(".lyra-html-editor__link-input").KeyUp(new KeyboardEventArgs { Key = "a" });
        Assert.Single(editor.FindAll(".lyra-html-editor__link"));
        editor.Find(".lyra-html-editor__link-input").KeyUp(new KeyboardEventArgs { Key = "Escape" });
        Assert.Empty(editor.FindAll(".lyra-html-editor__link"));

        await editor.InvokeAsync(editor.Instance.OpenLinkAsync);
        editor.Render();
        editor.Find(".lyra-html-editor__link-input").KeyUp(new KeyboardEventArgs { Key = "Enter" });
        Assert.Empty(editor.FindAll(".lyra-html-editor__link"));
        Assert.Empty(_visual.Invocations["exec"]);
    }

    [Fact]
    public async Task Shortcut_OutOfRangeOrOutsideTheVisualFace_RunsNothing()
    {
        var editor = RenderEditor();
        await editor.InvokeAsync(() => editor.Instance.HandleShortcutAsync(-1));
        await editor.InvokeAsync(() => editor.Instance.HandleShortcutAsync(5));

        var source = RenderEditor(parameters => parameters.Add(editor => editor.Mode, LyraHtmlEditorMode.Source));
        await source.InvokeAsync(() => source.Instance.HandleShortcutAsync(0));

        Assert.Empty(_visual.Invocations["exec"]);
    }

    [Fact]
    public async Task HtmlExport_WithoutTitleNorHeading_TakesTheDefaultTitle_AndTheFileItsDefaultName()
    {
        var download = JSInterop.SetupModule(LyraModules.DocumentEditor);
        download.SetupVoid("download", _ => true).SetVoidResult();
        var editor = RenderDocumentSheet();

        var html = await editor.InvokeAsync(editor.Instance.ExportHtmlAsync);
        editor.Find("[data-export=html]").Click();

        Assert.Contains("<title>Document</title>", html, StringComparison.Ordinal);
        Assert.Equal("document.html", Assert.Single(download.Invocations["download"]).Arguments[0]);
    }

    [Fact]
    public async Task Dispose_ReleasesTheDownloadScript_EvenOnALostCircuit_AndARenderAfterIsIgnored()
    {
        var runtime = new ManualJSRuntime { Module = new RecordingModule { DisposeFailure = new JSDisconnectedException("perdu") } };
        Services.AddSingleton<IJSRuntime>(runtime);
        var editor = RenderDocumentSheet();
        editor.Find("[data-export=text]").Click();
        Assert.Contains("download", runtime.Module.Calls);

        await editor.Instance.DisposeAsync();
        var calls = runtime.Module.Calls.Count;
        editor.Render();

        Assert.Equal(calls, runtime.Module.Calls.Count);
    }

    [Fact]
    public void TextParsing_SanitisesAndNeverFails()
    {
        var editor = Render<ParsingEditor>(parameters => parameters
            .Add(component => component.Value, Start)
            .Add(component => component.ValueExpression, () => _bound));

        Assert.True(editor.Instance.Parse("<p onclick=\"x()\">a</p>", out var result, out var message));
        Assert.Equal("<p>a</p>", result);
        Assert.Null(message);
    }

    /// <summary>Opens the text parsing of the editor, which its own input does not go through.</summary>
    public sealed class ParsingEditor : LyraHtmlEditor
    {
        public bool Parse(string? text, out string result, out string message) => TryParseValueFromString(text, out result, out message);
    }
}

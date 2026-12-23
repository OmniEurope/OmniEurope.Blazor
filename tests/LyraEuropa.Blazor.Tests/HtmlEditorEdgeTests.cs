using Bunit;
using LyraEuropa.Blazor.Components;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;

namespace LyraEuropa.Blazor.Tests;

/// <summary>
/// LyraHtmlEditor at the edges its other suites leave: locked both ways, a value the host empties under the
/// history, inputs and choices the browser sends without a value, a file name of blanks, a context menu
/// asked for in the source face or closed by a face switch, and what a command learns of the editor.
/// </summary>
public sealed class HtmlEditorEdgeTests : LyraBunitContext
{
    private const string Start = "<p>Bonjour</p>";
    private readonly string _bound = Start;
    private BunitJSModuleInterop Modules()
    {
        var visual = JSInterop.SetupModule(LyraModules.HtmlEditor);
        visual.Mode = JSRuntimeMode.Loose;
        JSInterop.SetupModule(LyraModules.Focus).Mode = JSRuntimeMode.Loose;
        JSInterop.SetupModule(LyraModules.Interop).Mode = JSRuntimeMode.Loose;
        return visual;
    }

    private IRenderedComponent<LyraHtmlEditor> RenderEditor(Action<ComponentParameterCollectionBuilder<LyraHtmlEditor>>? extra = null, List<string>? changes = null) =>
        this.RenderTrackedHtmlEditor(Start, () => _bound, changes, extra);

    [Fact]
    public void DisabledAndReadOnly_IsMarkedDisabledOnly()
    {
        Modules();
        var editor = RenderEditor(parameters => parameters.Add(editor => editor.Disabled, true).Add(editor => editor.ReadOnly, true));

        var classes = editor.Find(".lyra-html-editor").ClassList;
        Assert.Contains("lyra-html-editor--disabled", classes);
        Assert.DoesNotContain("lyra-html-editor--readonly", classes);
    }

    [Fact]
    public async Task ValueEmptiedByTheHost_GoesIntoTheHistoryAsEmpty()
    {
        Modules();
        var changes = new List<string>();
        var editor = RenderEditor(parameters => parameters.Add(editor => editor.Mode, LyraHtmlEditorMode.Source), changes);
        editor.Find("textarea").Input("<p>un</p>");

        editor.Render(parameters => parameters.Add(editor => editor.Value, null));
        Assert.Equal(string.Empty, editor.Find("textarea").TextContent);
        await editor.InvokeAsync(editor.Instance.UndoAsync);
        editor.Render(parameters => parameters.Add(editor => editor.Value, null));
        await editor.InvokeAsync(editor.Instance.RedoAsync);

        Assert.Equal(["<p>un</p>", Start, string.Empty], changes);
    }

    [Fact]
    public async Task NullValue_ExportsAsEmpty()
    {
        Modules();
        var editor = this.RenderTrackedHtmlEditor(null, () => _bound, extra: parameters => parameters
            .Add(editor => editor.Mode, LyraHtmlEditorMode.Source));

        Assert.Equal(string.Empty, await editor.InvokeAsync(editor.Instance.ExportTextAsync));
    }

    [Fact]
    public void InputAndChoiceWithoutAValue_AreReadAsEmpty()
    {
        Modules();
        var changes = new List<string>();
        var source = RenderEditor(parameters => parameters.Add(editor => editor.Mode, LyraHtmlEditorMode.Source), changes);
        source.Find("textarea").Input((object?)null);
        Assert.Equal([string.Empty], changes);

        var visual = RenderEditor(parameters => parameters.Add(editor => editor.Commands, LyraHtmlEditorCommands.Document));
        visual.Find(".lyra-html-editor__select").Change((object?)null);
        Assert.NotEmpty(visual.FindAll(".lyra-html-editor__select"));
    }

    [Fact]
    public void FileNameOfBlanks_DownloadsTheDefaultName()
    {
        Modules();
        var download = JSInterop.SetupModule(LyraModules.DocumentEditor);
        download.SetupVoid("download", _ => true).SetVoidResult();
        var editor = RenderEditor(parameters => parameters.Add(editor => editor.ShowStatusBar, true).Add(editor => editor.FileName, "  "));

        editor.Find("[data-export=text]").Click();

        Assert.Equal("document.txt", Assert.Single(download.Invocations["download"]).Arguments[0]);
    }

    [Fact]
    public async Task ContextMenu_AskedInTheSourceFace_OpensNothing_AndASwitchClosesAnOpenOne()
    {
        Modules();
        var extension = new MenuExtension();
        var source = RenderEditor(parameters => parameters.Add(editor => editor.Mode, LyraHtmlEditorMode.Source).Add(editor => editor.Extensions, [extension]));
        await source.InvokeAsync(() => source.Instance.HandleContextMenuAsync(10, 10, null));
        Assert.Empty(source.FindAll("[role=menu]"));

        var visual = RenderEditor(parameters => parameters.Add(editor => editor.Extensions, [extension]));
        await visual.InvokeAsync(() => visual.Instance.HandleContextMenuAsync(10, 10, null));
        Assert.NotEmpty(visual.FindAll("[role=menu]"));
        await visual.InvokeAsync(() => visual.Instance.RunBuiltInAsync(LyraHtmlEditorAction.ToggleSource, null));
        visual.Render();

        Assert.Empty(visual.FindAll("[role=menu]"));
    }

    /// <summary>What the probe command last learnt of the editor.</summary>
    private sealed class ProbedContext
    {
        public ElementReference? Seen { get; set; }

        public LyraHtmlEditorMode? Mode { get; set; }
    }

    /// <summary>A command "probe" that writes the surface and the face it is given into <paramref name="probed"/>.</summary>
    private static LyraHtmlEditorCommand Probe(ProbedContext probed) =>
        LyraHtmlEditorCommand.Create("probe", "Sonder", context =>
        {
            probed.Seen = context.SurfaceElement;
            probed.Mode = context.Mode;
            return Task.CompletedTask;
        });

    [Fact]
    public async Task CommandContext_TellsTheFace_AndTheSurfaceOfTheVisualOne()
    {
        Modules();
        var probed = new ProbedContext { Seen = null };
        var command = Probe(probed);
        var editor = RenderEditor(parameters => parameters.Add(editor => editor.Commands, [command]));

        await editor.Find("[data-command=probe]").ClickAsync(new());

        Assert.NotNull(probed.Seen);
        Assert.Equal(LyraHtmlEditorMode.Visual, probed.Mode);
    }

    [Fact]
    public async Task CommandContext_InTheSourceFace_HasNoSurface()
    {
        Modules();
        var probed = new ProbedContext { Seen = default(ElementReference) };
        var command = Probe(probed);
        var editor = RenderEditor(parameters => parameters
            .Add(editor => editor.Commands, [command])
            .Add(editor => editor.Mode, LyraHtmlEditorMode.Source));

        await editor.Find("[data-command=probe]").ClickAsync(new());

        Assert.Equal(LyraHtmlEditorMode.Source, probed.Mode);
        Assert.Null(probed.Seen);
    }

    private sealed class MenuExtension : LyraHtmlEditorExtension
    {
        public override IReadOnlyList<LyraHtmlEditorCommand> ContextMenu { get; } =
            [LyraHtmlEditorCommand.Create("note", "Annoter", _ => Task.CompletedTask)];
    }
}

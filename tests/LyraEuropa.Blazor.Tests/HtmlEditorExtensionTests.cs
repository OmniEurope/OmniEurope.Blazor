using System.Text.Json;
using Bunit;
using Microsoft.AspNetCore.Components.Web;
using LyraEuropa.Blazor.Components;

namespace LyraEuropa.Blazor.Tests;

/// <summary>
/// <see cref="LyraHtmlEditor.Extensions"/>: what an extension adds (toolbar, policy, shortcuts, inline
/// elements, context menu, selection) and the primitives its commands act through. The surface script
/// is bUnit's module double, so these tests cover what .NET sends to it and does with its answers.
/// </summary>
public sealed class HtmlEditorExtensionTests : LyraBunitContext
{
    private const string ModulePath = LyraModules.HtmlEditor;
    private const string FocusModulePath = LyraModules.Focus;

    [Fact]
    public void ArrangeToolbar_ByDefault_AppendsTheCommandsAfterASeparator()
    {
        JSInterop.SetupModule(ModulePath);
        var editor = RenderEditor(new TestExtension { ExtraCommands = [Command("stamp")] }, [LyraHtmlEditorCommands.Bold]);

        Assert.Equal(["bold", "stamp"], ToolbarNames(editor));
        Assert.Single(editor.FindAll(".lyra-html-editor__toolbar [role=separator]"));
    }

    [Fact]
    public void Extensions_ArrangeTheToolbarInTheirOrder_AndMayReorderIt()
    {
        JSInterop.SetupModule(ModulePath);
        var first = new TestExtension { ExtraCommands = [Command("first")] };
        var second = new TestExtension { Arrange = toolbar => [Command("save"), .. toolbar.Reverse()] };

        var editor = RenderEditor([first, second], [LyraHtmlEditorCommands.Bold]);

        Assert.Equal(["save", "first", "bold"], ToolbarNames(editor));
    }

    [Fact]
    public void Merge_KeepsWhatEitherPolicyKeeps_AndNullIsTheOtherSide()
    {
        var first = new LyraHtmlSanitizerPolicy { AdditionalCssClasses = ["note"], AdditionalTagAttributes = new Dictionary<string, IReadOnlyList<string>> { ["span"] = ["title"] } };
        var second = new LyraHtmlSanitizerPolicy { AdditionalCssClasses = ["formula"], AllowDataAttributes = true, AdditionalTagAttributes = new Dictionary<string, IReadOnlyList<string>> { ["SPAN"] = ["lang"] } };

        var merged = LyraHtmlSanitizerPolicy.Merge(first, second)!;

        Assert.Equal(["note", "formula"], merged.AdditionalCssClasses);
        Assert.True(merged.AllowDataAttributes);
        Assert.Equal(["title", "lang"], merged.AdditionalTagAttributes["span"]);
        Assert.Same(first, LyraHtmlSanitizerPolicy.Merge(first, null));
        Assert.Same(second, LyraHtmlSanitizerPolicy.Merge(null, second));
        Assert.Null(LyraHtmlSanitizerPolicy.Merge(null, null));
    }

    [Fact]
    public void ExtensionPolicies_AreMerged_WhereverTheValueIsSanitised()
    {
        var module = JSInterop.SetupModule(ModulePath);
        var value = "<p><span class=\"note\" data-marker=\"1\">N</span><span class=\"formula\">F</span><span class=\"other\">O</span></p>";
        var extension = new TestExtension { Policy = new LyraHtmlSanitizerPolicy { AdditionalCssClasses = ["formula"] } };

        Render<LyraHtmlEditor>(parameters => parameters
            .BindValue(() => value)
            .Add(component => component.Extensions, [new PolicyExtension(new LyraHtmlSanitizerPolicy { AdditionalCssClasses = ["note"], AllowDataAttributes = true }), extension]));

        var mount = Assert.Single(module.Invocations["mount"]);
        var html = (string)mount.Arguments[2]!;
        Assert.Contains("class=\"note\" data-marker=\"1\"", html, StringComparison.Ordinal);
        Assert.Contains("class=\"formula\"", html, StringComparison.Ordinal);
        Assert.DoesNotContain("other", html, StringComparison.Ordinal);
        var options = JsonSerializer.SerializeToElement(mount.Arguments[3]);
        var classes = options.GetProperty("classes").EnumerateArray().Select(item => item.GetString()).ToList();
        Assert.Contains("note", classes);
        Assert.Contains("formula", classes);
        Assert.DoesNotContain("other", classes);
    }

    [Fact]
    public void ANewListOfTheSameExtensions_DoesNotReconfigureTheSurface()
    {
        var module = JSInterop.SetupModule(ModulePath);
        var extension = new TestExtension { Policy = new LyraHtmlSanitizerPolicy { AdditionalCssClasses = ["note"] } };
        var editor = RenderEditor(extension, null);

        editor.Render(parameters => parameters.Add(component => component.Extensions, [extension]));

        Assert.Empty(module.Invocations["configure"]);
    }

    [Fact]
    public async Task TracksSelection_AsksTheSurfaceToReport_AndHandsTheSelectionToTheExtension()
    {
        var module = JSInterop.SetupModule(ModulePath);
        var extension = new TestExtension { Tracks = true };
        var editor = RenderEditor(extension, null);

        var options = module.SingleMountOptions();
        Assert.True(options.GetProperty("selection").GetBoolean());

        await editor.InvokeAsync(() => new HtmlEditorInteropBridge(editor.Instance).OnSelectionChanged(
            "{\"collapsed\":true,\"ancestors\":[{\"tag\":\"td\",\"classes\":[],\"data\":{},\"colspan\":2,\"rowspan\":3}]}"));

        var cell = Assert.Single(extension.Selections).Closest("td")!;
        Assert.Equal(2, cell.ColumnSpan);
        Assert.Equal(3, cell.RowSpan);
    }

    [Fact]
    public void SelectionNode_OutsideACell_SpansOne()
    {
        var node = Assert.Single(LyraHtmlEditorSelection.Parse("{\"ancestors\":[{\"tag\":\"p\",\"classes\":[],\"data\":{},\"colspan\":-4}]}").Ancestors);

        Assert.Equal(1, node.ColumnSpan);
        Assert.Equal(1, node.RowSpan);
    }

    [Theory]
    [InlineData("Ctrl+Shift+M", "ctrl+shift+m")]
    [InlineData("shift+cmd+m", "ctrl+shift+m")]
    [InlineData("Alt+Control+F", "ctrl+alt+f")]
    [InlineData("F9", "f9")]
    public void Shortcut_IsNormalised_ModifiersInAFixedOrder(string keys, string expected) =>
        Assert.Equal(expected, LyraHtmlEditorShortcut.Normalize(keys));

    [Theory]
    [InlineData("Ctrl+Z")]
    [InlineData("Ctrl+Shift+Z")]
    [InlineData("Meta+K")]
    [InlineData("Hyper+M")]
    [InlineData("Ctrl++")]
    public void Shortcut_ReservedMalformedOrUnknown_Throws(string keys) =>
        Assert.Throws<ArgumentException>(() => LyraHtmlEditorShortcut.Normalize(keys));

    [Fact]
    public async Task Shortcut_IsSentToTheSurface_AndRunsItsCommandFromTheBridge()
    {
        var module = JSInterop.SetupModule(ModulePath);
        module.Setup<string?>("read", _ => true).SetResult(null);
        var ran = 0;
        var extension = new TestExtension
        {
            ExtraCommands = [LyraHtmlEditorCommand.Create("stamp", "Tampon", _ => { ran++; return Task.CompletedTask; })],
            Keys = [new LyraHtmlEditorShortcut("Ctrl+Shift+S", "stamp")]
        };
        var editor = RenderEditor(extension, null);

        var options = module.SingleMountOptions();
        Assert.Equal(["ctrl+shift+s"], options.GetProperty("shortcuts").EnumerateArray().Select(item => item.GetString()));

        await editor.InvokeAsync(() => new HtmlEditorInteropBridge(editor.Instance).OnShortcut(0));

        Assert.Equal(1, ran);
    }

    [Fact]
    public void Shortcut_NamingNoCommand_Throws()
    {
        JSInterop.SetupModule(ModulePath);
        var extension = new TestExtension { Keys = [new LyraHtmlEditorShortcut("Ctrl+Shift+S", "missing")] };

        var error = Assert.Throws<InvalidOperationException>(() => RenderEditor(extension, null));

        Assert.Contains("missing", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Shortcut_DeclaredTwice_Throws()
    {
        JSInterop.SetupModule(ModulePath);
        var extension = new TestExtension
        {
            ExtraCommands = [Command("stamp")],
            Keys = [new LyraHtmlEditorShortcut("Ctrl+Shift+S", "stamp"), new LyraHtmlEditorShortcut("shift+ctrl+s", "stamp")]
        };

        Assert.Throws<InvalidOperationException>(() => RenderEditor(extension, null));
    }

    [Fact]
    public async Task InlineElement_IsActivatedWithItsElementAndText_AndReplacedThroughTheSanitiser()
    {
        var module = JSInterop.SetupModule(ModulePath);
        module.Setup<string?>("read", _ => true).SetResult(null);
        module.Setup<string?>("replaceActivated", _ => true).SetResult("<p>Texte <span class=\"note\">Neuve</span></p>");
        LyraHtmlEditorElementContext? activated = null;
        var extension = new TestExtension
        {
            Policy = new LyraHtmlSanitizerPolicy { AdditionalCssClasses = ["note"], AllowDataAttributes = true },
            Inline = [new LyraHtmlEditorInlineElement(".note", async context =>
            {
                activated = context;
                await context.ReplaceAsync("<span class=\"note\" onclick=\"x()\">Neuve</span>");
            })]
        };
        var bound = "<p>Texte <span class=\"note\" data-marker=\"1\">Ancienne</span></p>";
        var editor = this.RenderChangingHtmlEditor(bound, value => bound = value, parameters => parameters
            .Add(component => component.Extensions, [extension]));

        var options = module.SingleMountOptions();
        Assert.Equal([".note"], options.GetProperty("inline").EnumerateArray().Select(item => item.GetString()));

        await editor.InvokeAsync(() => new HtmlEditorInteropBridge(editor.Instance).OnElementActivated(
            0, "{\"tag\":\"span\",\"classes\":[\"note\"],\"data\":{\"data-marker\":\"1\"}}", "Ancienne"));

        Assert.NotNull(activated);
        Assert.Equal("1", activated!.Element.DataAttributes["data-marker"]);
        Assert.Equal("Ancienne", activated.Text);
        var replace = Assert.Single(module.Invocations["replaceActivated"]);
        Assert.Equal("<span class=\"note\">Neuve</span>", replace.Arguments[1]);
        Assert.Equal("<p>Texte <span class=\"note\">Neuve</span></p>", bound);
    }

    [Fact]
    public async Task InlineElement_SetText_KeepsTheElement_AndCommitsTheSurfaceResult()
    {
        var module = JSInterop.SetupModule(ModulePath);
        module.Setup<string?>("read", _ => true).SetResult(null);
        module.Setup<string?>("setActivatedText", _ => true).SetResult("<p><span class=\"note\" data-marker=\"1\">Revue</span></p>");
        var extension = new TestExtension
        {
            Policy = new LyraHtmlSanitizerPolicy { AdditionalCssClasses = ["note"], AllowDataAttributes = true },
            Inline = [new LyraHtmlEditorInlineElement(".note", context => context.SetTextAsync("Revue <b>"))]
        };
        var bound = "<p><span class=\"note\" data-marker=\"1\">Ancienne</span></p>";
        var editor = this.RenderChangingHtmlEditor(bound, value => bound = value, parameters => parameters
            .Add(component => component.Extensions, [extension]));

        await editor.InvokeAsync(() => new HtmlEditorInteropBridge(editor.Instance).OnElementActivated(
            0, "{\"tag\":\"span\",\"classes\":[\"note\"],\"data\":{\"data-marker\":\"1\"}}", "Ancienne"));

        // The text goes to the surface as text: the script sets textContent, never markup.
        Assert.Equal("Revue <b>", Assert.Single(module.Invocations["setActivatedText"]).Arguments[1]);
        Assert.Equal("<p><span class=\"note\" data-marker=\"1\">Revue</span></p>", bound);
    }

    [Fact]
    public async Task Suggestion_AsksTheSurfaceToOffer_AndReturnsTheFirstExtensionsProposal()
    {
        var module = JSInterop.SetupModule(ModulePath);
        var silent = new SuggestingExtension(_ => null);
        var proposing = new SuggestingExtension(text => text.EndsWith("sous", StringComparison.Ordinal) ? " réserve" : null);
        var editor = RenderEditor([silent, proposing], null);

        var options = module.SingleMountOptions();
        Assert.True(options.GetProperty("suggest").GetBoolean());
        var bridge = new HtmlEditorInteropBridge(editor.Instance);

        Assert.Equal(" réserve", await editor.InvokeAsync(() => bridge.OnSuggestionRequested("Avis favorable sous")));
        Assert.Null(await editor.InvokeAsync(() => bridge.OnSuggestionRequested("Autre chose")));
        Assert.Equal(["Avis favorable sous", "Autre chose"], silent.Asked);
    }

    [Fact]
    public void Suggestion_WithoutAnExtensionThatSuggests_IsNotOffered()
    {
        var module = JSInterop.SetupModule(ModulePath);
        RenderEditor(new TestExtension(), null);

        var options = module.SingleMountOptions();
        Assert.False(options.TryGetProperty("suggest", out _));
    }

    [Fact]
    public async Task Suggestion_InTheSourceFace_OrDisabled_IsNull()
    {
        var extension = new SuggestingExtension(_ => "suite");
        var editor = this.RenderHtmlEditor("<p>A</p>", parameters => parameters
            .Add(component => component.Mode, LyraHtmlEditorMode.Source)
            .Add(component => component.Extensions, [extension]));

        Assert.Null(await editor.InvokeAsync(() => new HtmlEditorInteropBridge(editor.Instance).OnSuggestionRequested("Avis favorable")));
        Assert.Empty(extension.Asked);
    }

    [Fact]
    public async Task InlineElement_WithAnUnknownPosition_OrMalformedElement_DoesNothing()
    {
        JSInterop.SetupModule(ModulePath);
        var activations = 0;
        var extension = new TestExtension { Inline = [new LyraHtmlEditorInlineElement(".note", _ => { activations++; return Task.CompletedTask; })] };
        var editor = RenderEditor(extension, null);
        var bridge = new HtmlEditorInteropBridge(editor.Instance);

        await editor.InvokeAsync(() => bridge.OnElementActivated(3, "{\"tag\":\"span\",\"classes\":[],\"data\":{}}", ""));
        await editor.InvokeAsync(() => bridge.OnElementActivated(0, "{\"classes\":[]}", ""));

        Assert.Equal(0, activations);
    }

    [Fact]
    public async Task ContextMenu_OpensAtThePointer_RunsACommand_AndCloses()
    {
        var module = JSInterop.SetupModule(ModulePath);
        module.Setup<string?>("read", _ => true).SetResult(null);
        module.SetupVoid("restoreMenuSelection", _ => true).SetVoidResult();
        var focus = JSInterop.SetupModule(FocusModulePath);
        focus.SetupVoid("openMenu", _ => true).SetVoidResult();
        focus.SetupVoid("closeMenu", _ => true).SetVoidResult();
        var ran = 0;
        var extension = new TestExtension
        {
            Menu =
            [
                LyraHtmlEditorCommand.Create("edit-note", "Modifier la note", _ => { ran++; return Task.CompletedTask; }),
                LyraHtmlEditorCommands.Separator,
                LyraHtmlEditorCommand.Create("never", "Jamais", _ => Task.CompletedTask) with { Enabled = _ => false }
            ]
        };
        var editor = RenderEditor(extension, null);

        var options = module.SingleMountOptions();
        Assert.True(options.GetProperty("menu").GetBoolean());
        Assert.Empty(editor.FindAll("[role=menu]"));

        await editor.InvokeAsync(() => new HtmlEditorInteropBridge(editor.Instance).OnContextMenu(120, 80, null, null));

        // The package's one menu engine, opened at the pointer over the surface.
        var open = Assert.Single(focus.Invocations["openMenu"]);
        Assert.Equal(editor.Find("[role=menu]").GetAttribute("id"), open.Arguments[0]);
        Assert.Equal("pointer", open.Arguments[3]);
        Assert.Equal(120d, open.Arguments[4]);
        Assert.Equal(80d, open.Arguments[5]);
        Assert.Contains("lyra-menu", editor.Find("[role=menu]").ClassList);
        Assert.Equal(["edit-note", "never"], editor.FindAll("[role=menu] [role=menuitem]").Select(item => item.GetAttribute("data-command")));
        Assert.All(editor.FindAll("[role=menu] [role=menuitem]"), item => Assert.Contains("lyra-menu__item", item.ClassList));
        Assert.True(editor.Find("[role=menuitem][data-command=never]").HasAttribute("disabled"));
        Assert.Single(editor.FindAll("[role=menu] [role=separator]"));

        await editor.Find("[role=menuitem][data-command=edit-note]").ClickAsync(new MouseEventArgs());

        Assert.Equal(1, ran);
        Assert.Empty(editor.FindAll("[role=menu]"));
        // The item closes the menu first, the focus back where the menu was asked for.
        var close = Assert.Single(focus.Invocations["closeMenu"]);
        Assert.Equal(true, close.Arguments[1]);
        // The selection the menu opened on is put back before the command acts.
        Assert.Single(module.Invocations["restoreMenuSelection"]);
    }

    [Fact]
    public async Task ContextMenu_Keys_AreThoseOfEveryMenu()
    {
        var module = JSInterop.SetupModule(ModulePath);
        module.Setup<string?>("read", _ => true).SetResult(null);
        var focus = JSInterop.SetupModule(FocusModulePath);
        focus.SetupVoid("openMenu", _ => true).SetVoidResult();
        focus.SetupVoid("closeMenu", _ => true).SetVoidResult();
        focus.SetupVoid("moveMenuFocus", _ => true).SetVoidResult();
        var extension = new TestExtension { Menu = [LyraHtmlEditorCommand.Create("edit-note", "Modifier la note", _ => Task.CompletedTask)] };
        var editor = RenderEditor(extension, null);
        await editor.InvokeAsync(() => new HtmlEditorInteropBridge(editor.Instance).OnContextMenu(10, 10, null, null));

        await editor.Find("[role=menu]").KeyDownAsync(new KeyboardEventArgs { Key = "ArrowDown" });
        Assert.Equal("ArrowDown", Assert.Single(focus.Invocations["moveMenuFocus"]).Arguments[1]);

        await editor.Find("[role=menu]").KeyDownAsync(new KeyboardEventArgs { Key = "Escape" });
        Assert.Empty(editor.FindAll("[role=menu]"));
        Assert.Equal(true, Assert.Single(focus.Invocations["closeMenu"]).Arguments[1]);
    }

    [Fact]
    public async Task ContextMenu_EnablesItsEntriesForTheSelectionWhereItOpens()
    {
        JSInterop.SetupModule(ModulePath);
        var focus = JSInterop.SetupModule(FocusModulePath);
        focus.SetupVoid("openMenu", _ => true).SetVoidResult();
        var extension = new TestExtension
        {
            Menu = [LyraHtmlEditorCommand.Create("remove-note", "Retirer", _ => Task.CompletedTask) with { Enabled = selection => selection?.ClosestWithClass("note") is not null }]
        };
        var editor = RenderEditor(extension, null);

        await editor.InvokeAsync(() => new HtmlEditorInteropBridge(editor.Instance).OnContextMenu(
            5, 5, "{\"collapsed\":false,\"ancestors\":[{\"tag\":\"span\",\"classes\":[\"note\"],\"data\":{}}]}", null));

        Assert.False(editor.Find("[role=menuitem][data-command=remove-note]").HasAttribute("disabled"));
    }

    [Fact]
    public async Task ContextMenu_WithoutEntries_LeavesTheBrowsersMenu()
    {
        var module = JSInterop.SetupModule(ModulePath);
        var editor = RenderEditor(new TestExtension(), null);

        var options = module.SingleMountOptions();
        Assert.False(options.TryGetProperty("menu", out _));

        await editor.InvokeAsync(() => new HtmlEditorInteropBridge(editor.Instance).OnContextMenu(10, 10, null, null));

        Assert.Empty(editor.FindAll("[role=menu]"));
    }

    [Fact]
    public async Task ReplaceClosest_SendsSanitisedHtml_CommitsTheResult_AndSaysWhetherItFoundTheElement()
    {
        var module = JSInterop.SetupModule(ModulePath);
        module.Setup<string?>("read", _ => true).SetResult(null);
        var answers = new Queue<string?>(["<p>x <span class=\"formula\">y</span></p>", null]);
        module.Setup<string?>("replaceClosest", _ => true).SetResult(null);
        var found = new List<bool>();
        var extension = new TestExtension
        {
            Policy = new LyraHtmlSanitizerPolicy { AdditionalCssClasses = ["formula"] },
            ExtraCommands = [LyraHtmlEditorCommand.Create("formula", "Formule", async context =>
                found.Add(await context.ReplaceClosestAsync("span.formula", "<span class=\"formula\"><script>x</script>y</span>")))]
        };
        var bound = "<p>x <span class=\"formula\">z</span></p>";
        var editor = this.RenderChangingHtmlEditor(bound, value => bound = value, parameters => parameters
            .Add(component => component.Extensions, [extension]));

        module.Setup<string?>("replaceClosest", _ => true).SetResult(answers.Dequeue());
        await editor.Find("button[data-command=formula]").ClickAsync(new MouseEventArgs());

        var call = Assert.Single(module.Invocations["replaceClosest"]);
        Assert.Equal("span.formula", call.Arguments[1]);
        Assert.Equal("<span class=\"formula\">y</span>", call.Arguments[2]);
        Assert.Equal("<p>x <span class=\"formula\">y</span></p>", bound);

        module.Setup<string?>("replaceClosest", _ => true).SetResult(answers.Dequeue());
        await editor.Find("button[data-command=formula]").ClickAsync(new MouseEventArgs());

        Assert.Equal([true, false], found);
        Assert.Equal("<p>x <span class=\"formula\">y</span></p>", bound);
    }

    [Fact]
    public async Task SelectedText_AndInsertText_GoThroughTheSurface()
    {
        var module = JSInterop.SetupModule(ModulePath);
        module.Setup<string?>("read", _ => true).SetResult(null);
        module.Setup<string?>("selectedText", _ => true).SetResult("deux mots");
        module.Setup<string?>("exec", _ => true).SetResult("<p>DEUX MOTS</p>");
        var extension = new TestExtension
        {
            ExtraCommands = [LyraHtmlEditorCommand.Create("upper", "Majuscules", async context =>
                await context.InsertTextAsync((await context.GetSelectedTextAsync()).ToUpperInvariant()))]
        };
        var bound = "<p>deux mots</p>";
        var editor = this.RenderChangingHtmlEditor(bound, value => bound = value, parameters => parameters
            .Add(component => component.Extensions, [extension]));

        await editor.Find("button[data-command=upper]").ClickAsync(new MouseEventArgs());

        var exec = Assert.Single(module.Invocations["exec"]);
        Assert.Equal("inserttext", exec.Arguments[1]);
        Assert.Equal("DEUX MOTS", exec.Arguments[2]);
        Assert.Equal("<p>DEUX MOTS</p>", bound);
    }

    [Fact]
    public async Task Primitives_InTheSourceFace_ChangeNothing()
    {
        var found = true;
        string selected = "?";
        var extension = new TestExtension
        {
            ExtraCommands = [LyraHtmlEditorCommand.Create("probe", "Sonde", async context =>
            {
                found = await context.ReplaceClosestAsync("span", "<b>x</b>");
                selected = await context.GetSelectedTextAsync();
                await context.InsertTextAsync("x");
            })]
        };
        var value = "<p>A</p>";
        var editor = Render<LyraHtmlEditor>(parameters => parameters
            .BindValue(() => value)
            .Add(component => component.Mode, LyraHtmlEditorMode.Source)
            .Add(component => component.Extensions, [extension]));

        await editor.Find("button[data-command=probe]").ClickAsync(new MouseEventArgs());

        Assert.False(found);
        Assert.Equal(string.Empty, selected);
        Assert.Equal("<p>A</p>", editor.Find("textarea").GetAttribute("value"));
    }

    private IRenderedComponent<LyraHtmlEditor> RenderEditor(LyraHtmlEditorExtension extension, IReadOnlyList<LyraHtmlEditorCommand>? commands) =>
        RenderEditor([extension], commands);

    private IRenderedComponent<LyraHtmlEditor> RenderEditor(IReadOnlyList<LyraHtmlEditorExtension> extensions, IReadOnlyList<LyraHtmlEditorCommand>? commands)
    {
        var value = "<p>A</p>";
        return Render<LyraHtmlEditor>(parameters => parameters
            .BindValue(() => value)
            .Add(component => component.Commands, commands)
            .Add(component => component.Extensions, extensions));
    }

    private static LyraHtmlEditorCommand Command(string name) => LyraHtmlEditorCommand.Create(name, name, _ => Task.CompletedTask);

    private static List<string?> ToolbarNames(IRenderedComponent<LyraHtmlEditor> editor) =>
        editor.FindAll(".lyra-html-editor__toolbar [data-command]").Select(element => element.GetAttribute("data-command")).ToList();

    private sealed class SuggestingExtension(Func<string, string?> propose) : LyraHtmlEditorExtension
    {
        public List<string> Asked { get; } = [];

        public override bool SuggestsText => true;

        public override Task<string?> SuggestAsync(string textBeforeCaret)
        {
            Asked.Add(textBeforeCaret);
            return Task.FromResult(propose(textBeforeCaret));
        }
    }

    private sealed class TestExtension : LyraHtmlEditorExtension
    {
        public IReadOnlyList<LyraHtmlEditorCommand> ExtraCommands { get; init; } = [];
        public Func<IReadOnlyList<LyraHtmlEditorCommand>, IReadOnlyList<LyraHtmlEditorCommand>>? Arrange { get; init; }
        public LyraHtmlSanitizerPolicy? Policy { get; init; }
        public IReadOnlyList<LyraHtmlEditorShortcut> Keys { get; init; } = [];
        public IReadOnlyList<LyraHtmlEditorInlineElement> Inline { get; init; } = [];
        public IReadOnlyList<LyraHtmlEditorCommand> Menu { get; init; } = [];
        public bool Tracks { get; init; }
        public List<LyraHtmlEditorSelection> Selections { get; } = [];

        public override IReadOnlyList<LyraHtmlEditorCommand> Commands => ExtraCommands;
        public override LyraHtmlSanitizerPolicy? SanitizerPolicy => Policy;
        public override IReadOnlyList<LyraHtmlEditorShortcut> Shortcuts => Keys;
        public override IReadOnlyList<LyraHtmlEditorInlineElement> InlineElements => Inline;
        public override IReadOnlyList<LyraHtmlEditorCommand> ContextMenu => Menu;
        public override bool TracksSelection => Tracks;

        public override IReadOnlyList<LyraHtmlEditorCommand> ArrangeToolbar(IReadOnlyList<LyraHtmlEditorCommand> toolbar) =>
            Arrange is null ? base.ArrangeToolbar(toolbar) : Arrange(toolbar);

        public override Task OnSelectionChangedAsync(LyraHtmlEditorSelection selection)
        {
            Selections.Add(selection);
            return Task.CompletedTask;
        }
    }
}

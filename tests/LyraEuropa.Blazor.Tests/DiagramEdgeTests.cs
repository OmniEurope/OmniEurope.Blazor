using Bunit;
using LyraEuropa.Blazor.Components;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.JSInterop;

namespace LyraEuropa.Blazor.Tests;

/// <summary>
/// LyraMindMap and its toolbar and panel at their edges: the host's labels whole or partial, no document,
/// the map's own document handed back, a map locked while linking, a selection a new document drops, the
/// canvas script failing, gone or answering nothing, and the panel and toolbar used without a selection
/// or outside a map.
/// </summary>
public sealed class DiagramEdgeTests : LyraBunitContext
{
    private static void Press(IRenderedComponent<LyraMindMap> map, string key) =>
        map.Find("svg.lyra-mindmap__canvas").KeyDown(new KeyboardEventArgs { Key = key });

    // The sample map with the node properties panel, given <paramref name="panelId"/> as its id when there is one.
    private IRenderedComponent<LyraMindMap> RenderWithAPanel(
        string? panelId,
        Action<ComponentParameterCollectionBuilder<LyraMindMap>>? more = null) =>
        Render<LyraMindMap>(parameters =>
        {
            parameters.Add(component => component.Document, MindMapComponentTests.Sample());
            more?.Invoke(parameters);
            parameters.Add(component => component.PanelContent, builder => ChartRenderTreeHelpers.Child<LyraMindMapNodeProperties>(
                builder,
                0,
                panelId is null ? [] : [(nameof(LyraMindMapNodeProperties.Id), panelId)]));
        });

    [Fact]
    public void Labels_OfTheHost_ReplaceTheDefaults_AndMissingOnesFallBack()
    {
        var labels = new LyraMindMapLabels
        {
            Rename = "R", Duplicate = "D", AddLink = "L", LinkSelectSource = "S", LinkSelectTarget = "T", Center = "C", Delete = "X"
        };
        var full = Render<LyraMindMap>(parameters => parameters.Add(component => component.Document, MindMapComponentTests.Sample()).Add(component => component.ContextLabels, labels));
        var empty = Render<LyraMindMap>(parameters => parameters.Add(component => component.Document, MindMapComponentTests.Sample()).Add(component => component.ContextLabels, new LyraMindMapLabels()));

        Assert.Equal(["R", "D", "L", "S", "T", "C", "X"], [full.Instance.RenameLabel, full.Instance.DuplicateLabel, full.Instance.AddLinkLabel,
            full.Instance.LinkSelectSourceLabel, full.Instance.LinkSelectTargetLabel, full.Instance.CenterLabel, full.Instance.DeleteLabel]);
        Assert.All([empty.Instance.RenameLabel, empty.Instance.DuplicateLabel, empty.Instance.AddLinkLabel, empty.Instance.LinkSelectSourceLabel,
            empty.Instance.LinkSelectTargetLabel, empty.Instance.CenterLabel, empty.Instance.DeleteLabel], label => Assert.False(string.IsNullOrWhiteSpace(label)));
    }

    [Fact]
    public async Task MapWithoutDocument_IsEmpty_LockedCannotUndo_AndCentersNothing()
    {
        var map = Render<LyraMindMap>(parameters => parameters.Add(component => component.ReadOnly, true));

        Assert.Empty(map.FindAll(".lyra-mindmap__node"));
        Assert.False(map.Instance.CanUndo);
        await map.InvokeAsync(map.Instance.CenterOnSelectionAsync);
    }

    [Fact]
    public void DocumentHandedBack_IsKeptAsItIs_AndANewOneWithoutTheSelectionReportsNoSelection()
    {
        LyraMindMapDocument? emitted = null;
        var selections = new List<LyraMindMapNode?>();
        var map = Render<LyraMindMap>(parameters => parameters
            .Add(component => component.Document, MindMapComponentTests.Sample())
            .Add(component => component.DocumentChanged, document => emitted = document)
            .Add(component => component.OnNodeSelect, node => selections.Add(node)));
        Press(map, "Home");
        Press(map, "n");
        Assert.NotNull(emitted);

        map.Render(parameters => parameters.Add(component => component.Document, emitted));
        map.Render(parameters => parameters.Add(component => component.Document, new LyraMindMapDocument { RootId = "x", Nodes = [new LyraMindMapNode { Id = "x", Label = "X" }] }));

        Assert.Null(selections[^1]);
    }

    [Fact]
    public void MapLockedWhileLinking_LeavesTheLinkMode()
    {
        var map = Render<LyraMindMap>(parameters => parameters
            .Add(component => component.Document, MindMapComponentTests.Sample())
            .Add(component => component.DocumentChanged, _ => { })
            .Add(component => component.ToolbarContent, builder =>
            {
                builder.OpenComponent<LyraMindMapToolbar>(0);
                builder.AddComponentParameter(1, nameof(LyraMindMapToolbar.Label), "Outils");
                builder.CloseComponent();
            }));
        Press(map, "Home");
        map.Find("[data-lyra-mindmap-action=link]").Click();
        Assert.Equal("true", map.Find("[data-lyra-mindmap-action=link]").GetAttribute("aria-pressed"));

        map.Render(parameters => parameters.Add(component => component.ReadOnly, true));

        Assert.Empty(map.FindAll(".lyra-mindmap__node--link-source"));
    }

    [Fact]
    public void Toolbar_CentersAndFits()
    {
        var views = new List<LyraMindMapViewState>();
        var map = Render<LyraMindMap>(parameters => parameters
            .Add(component => component.Document, MindMapComponentTests.Sample())
            .Add(component => component.ViewStateChanged, view => views.Add(view))
            .Add(component => component.ToolbarContent, builder =>
            {
                builder.OpenComponent<LyraMindMapToolbar>(0);
                builder.CloseComponent();
            }));
        Press(map, "Home");

        map.Find("[data-lyra-mindmap-action=center]").Click();
        map.FindAll("[data-lyra-mindmap-action]").First(button => button.GetAttribute("data-lyra-mindmap-action") is "fit" or "fit-view").Click();
        map.Render(parameters => parameters.Add(component => component.Label, "Carte"));

        Assert.NotNull(map.Find("[data-lyra-mindmap-action=center]"));
    }

    [Fact]
    public void PanelAndToolbar_OutsideAMap_AreRefused()
    {
        Assert.Throws<InvalidOperationException>(() => Render<LyraMindMapNodeProperties>());
        Assert.Throws<InvalidOperationException>(() => Render<LyraMindMapToolbar>());
    }

    [Fact]
    public void Panel_StaysInPlaceWithoutSelection_SoPressingANodeDoesNotNarrowTheCanvas()
    {
        var map = RenderWithAPanel("proprietes");

        var empty = map.Find("section.lyra-mindmap-properties");
        Assert.Contains("lyra-mindmap-properties--empty", empty.ClassList);
        Assert.Equal("proprietes", empty.Id);
        Assert.Equal("Propriétés du nœud", map.Find($"#{empty.GetAttribute("aria-labelledby")}").TextContent);
        Assert.Equal("Sélectionnez un nœud pour modifier ses propriétés.", empty.QuerySelector(".lyra-mindmap-properties__hint")!.TextContent);
        Assert.Empty(map.FindAll(".lyra-mindmap-properties input"));

        Press(map, "Home");

        var filled = map.Find("section.lyra-mindmap-properties");
        Assert.DoesNotContain("lyra-mindmap-properties--empty", filled.ClassList);
        Assert.NotEmpty(map.FindAll(".lyra-mindmap-properties input"));
    }

    [Fact]
    public async Task Panel_WithoutSelection_ShowsTheRootGroup_EditsNothing_AndRefusesAnUnknownGroup()
    {
        var changes = new List<LyraMindMapDocument>();
        var map = RenderWithAPanel("proprietes", parameters => parameters
            .Add(component => component.DocumentChanged, document => changes.Add(document)));
        map.Render(parameters => parameters.Add(component => component.Label, "Carte"));
        Assert.Equal(LyraMindMapGroups.Root, LyraMindMapGroups.Resolve("inconnu"));
        Assert.Equal(LyraMindMapGroups.Root, LyraMindMapGroups.Resolve(null));

        Press(map, "Home");
        var select = map.FindAll("#proprietes-color, select").First();
        await select.ChangeAsync(new ChangeEventArgs { Value = "inconnu" });

        Assert.Empty(changes);
    }

    [Fact]
    public async Task Panel_WithASelection_RecoloursItAndFollowsANewPanelId()
    {
        LyraMindMapDocument current = MindMapComponentTests.Sample();
        RenderFragment Panel(string id) => builder =>
        {
            builder.OpenComponent<LyraMindMapNodeProperties>(0);
            builder.AddComponentParameter(1, nameof(LyraMindMapNodeProperties.Id), id);
            builder.CloseComponent();
        };
        var map = Render<LyraMindMap>(parameters => parameters
            .Add(component => component.Document, current)
            .Add(component => component.DocumentChanged, document => current = document)
            .Add(component => component.PanelContent, Panel("proprietes")));
        Press(map, "Home");

        map.Find(".lyra-mindmap-properties .lyra-mindmap__swatch--green").Click();
        Assert.Equal(LyraMindMapGroups.Green, current.Nodes.Single(node => node.Id == "root").Group);

        // The same map handed again with a new panel id: the panel stays subscribed and follows the map.
        map.Render(parameters => parameters.Add(component => component.PanelContent, Panel("autre")));
        await map.InvokeAsync(() => new MindMapInteropBridge(map.Instance).NodePressed("left"));
        Assert.Equal("autre", map.Find(".lyra-mindmap-properties").Id);
        Assert.Equal("true", map.Find(".lyra-mindmap-properties .lyra-mindmap__swatch--green").GetAttribute("aria-pressed"));
    }

    [Fact]
    public void Toolbar_HandedANewLabel_StaysOnItsMap()
    {
        RenderFragment Toolbar(string label) => builder =>
        {
            builder.OpenComponent<LyraMindMapToolbar>(0);
            builder.AddComponentParameter(1, nameof(LyraMindMapToolbar.Label), label);
            builder.CloseComponent();
        };
        var map = Render<LyraMindMap>(parameters => parameters
            .Add(component => component.Document, MindMapComponentTests.Sample())
            .Add(component => component.DocumentChanged, _ => { })
            .Add(component => component.ToolbarContent, Toolbar("Outils")));

        map.Render(parameters => parameters.Add(component => component.ToolbarContent, Toolbar("Barre")));
        Press(map, "Home");

        Assert.Equal("Barre", map.Find(".lyra-mindmap-toolbar").GetAttribute("aria-label"));
        Assert.Null(map.Find("[data-lyra-mindmap-action=link]").GetAttribute("disabled"));
    }

    [Fact]
    public async Task DroppedUnknownNodes_ChangeNothing_AndALinkPressedAfterANode_ReportsNoNode()
    {
        var changes = new List<LyraMindMapDocument>();
        var selections = new List<LyraMindMapNode?>();
        var map = Render<LyraMindMap>(parameters => parameters
            .Add(component => component.Document, MindMapComponentTests.Sample())
            .Add(component => component.DocumentChanged, document => changes.Add(document))
            .Add(component => component.OnNodeSelect, node => selections.Add(node)));
        var bridge = new MindMapInteropBridge(map.Instance);

        await map.InvokeAsync(() => bridge.NodesMoved([new MindMapNodeMove("ghost", 1, 1), new MindMapNodeMove("left", double.NaN, 1)]));
        Assert.Empty(changes);

        Press(map, "Home");
        await map.InvokeAsync(() => bridge.EdgePressed(0));

        Assert.Equal("root", selections[0]!.Id);
        Assert.Null(selections[^1]);
    }

    [Fact]
    public async Task NewDocument_ForgetsALinkAndALinkSourceItNoLongerHas()
    {
        var map = Render<LyraMindMap>(parameters => parameters
            .Add(component => component.Document, MindMapComponentTests.Sample())
            .Add(component => component.DocumentChanged, _ => { }));
        var bridge = new MindMapInteropBridge(map.Instance);
        var smaller = MindMapComponentTests.Sample() with { Edges = [new LyraMindMapEdge { From = "root", To = "right" }] };

        await map.InvokeAsync(() => bridge.EdgePressed(2));
        map.Render(parameters => parameters.Add(component => component.Document, smaller));
        Assert.Empty(map.FindAll(".lyra-mindmap__edge--selected"));

        await map.InvokeAsync(() => map.Instance.DispatchAsync(() => map.Instance.StartLinkModeAsync()));
        await map.InvokeAsync(() => bridge.NodePressed("left"));
        // A new document that still draws the source keeps it.
        map.Render(parameters => parameters.Add(component => component.Document, smaller with { }));
        Assert.Contains("Cliquez sur le nœud cible", map.Find(".lyra-mindmap__banner").TextContent, StringComparison.Ordinal);
        map.Render(parameters => parameters.Add(component => component.Document,
            smaller with { Nodes = [.. smaller.Nodes.Where(node => node.Id != "left")] }));

        Assert.True(map.Instance.IsLinking);
        Assert.Contains("Cliquez sur le nœud source", map.Find(".lyra-mindmap__banner").TextContent, StringComparison.Ordinal);
    }

    [Fact]
    public async Task CanvasResize_ToNothingOrToTheSameSize_KeepsTheView()
    {
        var map = Render<LyraMindMap>(parameters => parameters.Add(component => component.Document, MindMapComponentTests.Sample()));
        var bridge = new MindMapInteropBridge(map.Instance);
        await map.InvokeAsync(() => bridge.Resized(900, 700));
        var view = map.Instance.CurrentView;

        await map.InvokeAsync(() => bridge.Resized(0, 700));
        await map.InvokeAsync(() => bridge.Resized(900, -1));
        await map.InvokeAsync(() => bridge.Resized(900, 700));

        Assert.Equal(view, map.Instance.CurrentView);
    }

    [Fact]
    public void ViewStateTakenAway_KeepsTheViewItGave()
    {
        var given = new LyraMindMapViewState(12, 34, 1.5);
        var map = Render<LyraMindMap>(parameters => parameters
            .Add(component => component.Document, MindMapComponentTests.Sample())
            .Add(component => component.ViewState, given));

        map.Render(parameters => parameters.Add(component => component.ViewState, (LyraMindMapViewState?)null));

        Assert.Equal(given, map.Instance.CurrentView);
    }

    [Fact]
    public void CanvasScript_MeasuringNothing_AndFocusingTheLabel_Succeed()
    {
        var runtime = new ManualJSRuntime();
        runtime.Module.Answers["measure"] = Array.Empty<MindMapMeasurement>();
        Services.AddSingleton<IJSRuntime>(runtime);
        var map = RenderWithAPanel(null);

        Press(map, "Home");
        Press(map, "F2");

        Assert.Contains("measure", runtime.Module.Calls);
        Assert.Contains("focusById", runtime.Module.Calls);
        Assert.NotEmpty(map.FindAll(".lyra-mindmap__node"));
    }

    [Fact]
    public void ImportFailing_LeavesTheMapDrawnWithoutItsScript()
    {
        Services.AddSingleton<IJSRuntime>(new ManualJSRuntime { ImportFailure = new JSDisconnectedException("perdu") });
        var map = Render<LyraMindMap>(parameters => parameters.Add(component => component.Document, MindMapComponentTests.Sample()));

        map.Render(parameters => parameters.Add(component => component.Label, "Carte"));

        Assert.NotEmpty(map.FindAll(".lyra-mindmap__node"));
    }

    [Fact]
    public async Task CanvasScript_AnsweringNothingOrLost_IsQuiet_AndFocusAfterDisposalDoesNothing()
    {
        var runtime = new ManualJSRuntime { Module = new RecordingModule { DisposeFailure = new JSDisconnectedException("perdu") } };
        runtime.Module.CallFailures["focusById"] = new JSDisconnectedException("perdu");
        runtime.Module.CallFailures["detach"] = new JSDisconnectedException("perdu");
        Services.AddSingleton<IJSRuntime>(runtime);
        var map = RenderWithAPanel(null);
        Press(map, "Home");
        Press(map, "F2");
        Assert.Contains("focusById", runtime.Module.Calls);

        await map.Instance.DisposeAsync();
        await map.InvokeAsync(() => map.Instance.FocusElementAsync("x"));
        map.Render();

        Assert.Single(runtime.Module.Calls, call => call == "focusById");
    }

    [Fact]
    public void CanvasScriptLostDuringItsFirstRender_IsQuiet()
    {
        var runtime = new ManualJSRuntime();
        runtime.Module.CallFailures["attach"] = new JSDisconnectedException("perdu");
        Services.AddSingleton<IJSRuntime>(runtime);

        var map = Render<LyraMindMap>(parameters => parameters.Add(component => component.Document, MindMapComponentTests.Sample()));

        Assert.Equal(["attach"], runtime.Module.Calls);
        Assert.NotEmpty(map.FindAll(".lyra-mindmap__node"));
    }

    [Fact]
    public async Task MapGoneBeforeItsScript_ReleasesNoBridge()
    {
        var runtime = new ManualJSRuntime { HoldImports = true };
        Services.AddSingleton<IJSRuntime>(runtime);
        var map = Render<LyraMindMap>(parameters => parameters.Add(component => component.Document, MindMapComponentTests.Sample()));

        await map.Instance.DisposeAsync();

        Assert.Empty(runtime.Module.Calls);
        runtime.PendingImport.SetResult(runtime.Module);
    }
}

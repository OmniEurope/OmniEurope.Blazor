using System.Globalization;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using LyraEuropa.Blazor.Components;

namespace LyraEuropa.Blazor.Tests;

/// <summary>
/// <see cref="LyraMindMapToolbar"/> and <see cref="LyraMindMapNodeProperties"/> placed in a map, as a
/// host places them.
/// </summary>
public sealed class MindMapToolbarAndPropertiesTests : LyraBunitContext
{
    [Fact]
    public void Toolbar_OffersTheActionsOfTheOriginalPageInItsOrder()
    {
        var map = RenderMap(MindMapComponentTests.Sample());

        var toolbar = map.Find(".lyra-mindmap-toolbar");
        Assert.Equal("group", toolbar.GetAttribute("role"));
        Assert.Equal("Actions de la carte mentale", toolbar.GetAttribute("aria-label"));
        Assert.Equal(map.Find("svg").Id, toolbar.GetAttribute("aria-controls"));
        Assert.Equal(
            ["Nœud", "Supprimer", "Dupliquer", "Lien", "Centrer", "Réorganiser", "Ajuster"],
            toolbar.QuerySelectorAll("button").Select(button => button.TextContent.Trim()));
        Assert.All(toolbar.QuerySelectorAll("button"), button => Assert.Equal("button", button.GetAttribute("type")));
    }

    [Fact]
    public void Toolbar_DisablesWhatNeedsASelectionUntilThereIsOne()
    {
        var map = RenderMap(MindMapComponentTests.Sample());

        Assert.True(Action(map, "delete").HasAttribute("disabled"));
        Assert.True(Action(map, "duplicate").HasAttribute("disabled"));
        Assert.True(Action(map, "center").HasAttribute("disabled"));

        map.Find("svg").KeyDown(new KeyboardEventArgs { Key = "Home" });

        Assert.False(Action(map, "delete").HasAttribute("disabled"));
        Assert.False(Action(map, "duplicate").HasAttribute("disabled"));
        Assert.False(Action(map, "center").HasAttribute("disabled"));
    }

    [Fact]
    public void ToolbarActions_ChangeTheMap()
    {
        LyraMindMapDocument current = MindMapComponentTests.Sample();
        var map = RenderMap(current, changed: value => current = value);

        Action(map, "add").Click();
        Assert.Contains(current.Nodes, node => node is { Id: "node_1", Label: "Nouveau" });

        Action(map, "duplicate").Click();
        Assert.Contains(current.Nodes, node => node.Id == "node_2");

        Action(map, "delete").Click();
        Assert.DoesNotContain(current.Nodes, node => node.Id == "node_2");

        Action(map, "link").Click();
        Assert.Equal("true", Action(map, "link").GetAttribute("aria-pressed"));
        Assert.True(map.Instance.IsLinking);

        map.Find("svg").KeyDown(new KeyboardEventArgs { Key = "Escape" });
        Assert.Equal("false", Action(map, "link").GetAttribute("aria-pressed"));

        Action(map, "layout").Click();
        Assert.Equal("Carte réorganisée.", map.Instance.Announcement);
    }

    [Fact]
    public void ToolbarOfAReadOnlyMap_KeepsOnlyCentringAndFitting()
    {
        var map = RenderMap(MindMapComponentTests.Sample(), readOnly: true);

        Assert.Equal(["Centrer", "Ajuster"], map.FindAll(".lyra-mindmap-toolbar button").Select(button => button.TextContent.Trim()));
    }

    [Fact]
    public void ToolbarLabels_FollowTheMapContextLabels()
    {
        var map = RenderMap(MindMapComponentTests.Sample(), labels: new LyraMindMapLabels { AutoLayout = "Ranger", FitView = "Tout voir" });

        Assert.Equal("Ranger", Action(map, "layout").TextContent.Trim());
        Assert.Equal("Tout voir", Action(map, "fit").TextContent.Trim());
    }

    [Fact]
    public void ToolbarOutsideAMap_FailsWithAnExplicitMessage()
    {
        var exception = Assert.Throws<InvalidOperationException>(() => Render<LyraMindMapToolbar>());

        Assert.Contains("ToolbarContent", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Properties_EditOnlyASelectedNode_AndTheEmptyPanelKeepsItsPlace()
    {
        var map = RenderMap(MindMapComponentTests.Sample());
        Assert.Contains("lyra-mindmap-properties--empty", map.Find(".lyra-mindmap-properties").ClassList);
        Assert.Empty(map.FindAll(".lyra-mindmap-properties input"));

        await map.InvokeAsync(() => new MindMapInteropBridge(map.Instance).NodePressed("root"));

        var panel = map.Find(".lyra-mindmap-properties");
        Assert.Equal("Propriétés du nœud", panel.QuerySelector(".lyra-mindmap-properties__title")!.TextContent);
        Assert.Equal("Centre", map.Find("#props-label").GetAttribute("value"));
        Assert.Equal("20", map.Find("#props-font-size").GetAttribute("value"));
        Assert.Equal("8", map.Find("#props-font-size").GetAttribute("min"));
        Assert.Equal("48", map.Find("#props-font-size").GetAttribute("max"));
        Assert.Equal("500", map.Find("#props-width").GetAttribute("max"));
        Assert.Equal("300", map.Find("#props-height").GetAttribute("max"));
        Assert.Equal(LyraMindMapGroups.Palette.Count, panel.QuerySelectorAll(".lyra-mindmap__swatch").Length);
        Assert.Equal("true", panel.QuerySelector(".lyra-mindmap__swatch--root")!.GetAttribute("aria-pressed"));
        Assert.Equal("true", panel.QuerySelectorAll(".lyra-toggle-button")[0].GetAttribute("aria-pressed"));
        Assert.Equal("false", panel.QuerySelectorAll(".lyra-toggle-button")[1].GetAttribute("aria-pressed"));
        Assert.Equal("0 = taille automatique", panel.QuerySelector(".lyra-mindmap-properties__hint")!.TextContent);
        Assert.DoesNotMatch(MindMapComponentTests.InlineStyle, map.Markup);

        await map.InvokeAsync(() => new MindMapInteropBridge(map.Instance).BackgroundPressed());
        Assert.Contains("lyra-mindmap-properties--empty", map.Find(".lyra-mindmap-properties").ClassList);
        Assert.Empty(map.FindAll(".lyra-mindmap-properties input"));
    }

    [Fact]
    public async Task PropertyEdits_AreMapChanges()
    {
        LyraMindMapDocument current = MindMapComponentTests.Sample();
        var map = RenderMap(current, changed: value => current = value);
        await map.InvokeAsync(() => new MindMapInteropBridge(map.Instance).NodePressed("left"));
        LyraMindMapNode Left() => current.Nodes.Single(node => node.Id == "left");

        map.Find("#props-label").Input("Gauche renommée");
        Assert.Equal("Gauche renommée", Left().Label);
        Assert.Equal("Gauche renommée", MindMapComponentTests.Node(map, "left").QuerySelector("text")!.TextContent);

        map.Find("#props-color").Change(LyraMindMapGroups.Palette.ToList().IndexOf(LyraMindMapGroups.Indigo).ToString(CultureInfo.InvariantCulture));
        Assert.Equal(LyraMindMapGroups.Indigo, Left().Group);

        map.Find(".lyra-mindmap-properties .lyra-mindmap__swatch--teal").Click();
        Assert.Equal(LyraMindMapGroups.Teal, Left().Group);

        map.Find("#props-font-size").Change("99");
        Assert.Equal(48, Left().FontSize);

        map.FindAll(".lyra-mindmap-properties .lyra-toggle-button")[0].Click();
        map.FindAll(".lyra-mindmap-properties .lyra-toggle-button")[1].Click();
        Assert.True(Left().Bold);
        Assert.True(Left().Italic);

        map.Find("#props-width").Change("120");
        map.Find("#props-height").Change("-4");
        Assert.Equal((120, 0), (Left().Width, Left().Height));
        Assert.Equal("120", MindMapComponentTests.Node(map, "left").QuerySelector("rect.lyra-mindmap__node-shape")!.GetAttribute("width"));

        map.Find("svg").KeyDown(new KeyboardEventArgs { Key = "z", CtrlKey = true });
        Assert.Equal(0, Left().Width);
    }

    [Fact]
    public async Task PropertiesOfAReadOnlyMap_AreShownButDisabled()
    {
        var map = RenderMap(MindMapComponentTests.Sample(), readOnly: true);
        await map.InvokeAsync(() => new MindMapInteropBridge(map.Instance).NodePressed("left"));

        Assert.True(map.Find("#props-label").HasAttribute("disabled"));
        Assert.True(map.Find("#props-color").HasAttribute("disabled"));
        Assert.All(map.FindAll(".lyra-mindmap-properties button"), button => Assert.True(button.HasAttribute("disabled")));
    }

    [Fact]
    public async Task RenameRequest_WithoutAHostHandler_FocusesThePanelTextField()
    {
        var module = JSInterop.SetupModule(LyraModules.MindMap);
        module.SetupVoid("focusById", "props-label");
        var map = RenderMap(MindMapComponentTests.Sample());
        await map.InvokeAsync(() => new MindMapInteropBridge(map.Instance).NodePressed("left"));

        map.Find("svg").KeyDown(new KeyboardEventArgs { Key = "F2" });

        Assert.Single(module.Invocations["focusById"]);
    }

    private IRenderedComponent<LyraMindMap> RenderMap(
        LyraMindMapDocument document,
        Action<LyraMindMapDocument>? changed = null,
        bool readOnly = false,
        LyraMindMapLabels? labels = null) =>
        Render<LyraMindMap>(parameters => parameters
            .Add(component => component.Document, document)
            .Add(component => component.ReadOnly, readOnly)
            .Add(component => component.ContextLabels, labels)
            .Add(component => component.DocumentChanged, value => changed?.Invoke(value))
            .Add(component => component.ToolbarContent, (RenderFragment)(builder =>
            {
                builder.OpenComponent<LyraMindMapToolbar>(0);
                builder.CloseComponent();
            }))
            .Add(component => component.PanelContent, (RenderFragment)(builder =>
            {
                builder.OpenComponent<LyraMindMapNodeProperties>(0);
                builder.AddComponentParameter(1, nameof(LyraMindMapNodeProperties.Id), "props");
                builder.CloseComponent();
            })));

    private static AngleSharp.Dom.IElement Action(IRenderedComponent<LyraMindMap> map, string action) =>
        map.Find($".lyra-mindmap-toolbar [data-lyra-mindmap-action='{action}']");
}

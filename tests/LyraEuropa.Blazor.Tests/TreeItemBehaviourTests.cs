using AngleSharp.Dom;
using Bunit;
using LyraEuropa.Blazor.Components;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;

namespace LyraEuropa.Blazor.Tests;

/// <summary>
/// LyraTreeItem: the keys of an item, an item rendered without its tree, the drag gestures that land
/// nowhere, and children loads that fail or are replaced.
/// </summary>
public sealed class TreeItemBehaviourTests : LyraBunitContext
{
    private static IElement Item(IRenderedComponent<TreeDragDropTestHost> host, string text) =>
        host.FindAll(".lyra-tree__item").First(item => item.QuerySelector(".lyra-tree__row")!.TextContent.Contains(text, StringComparison.Ordinal));

    private static IElement Row(IRenderedComponent<TreeDragDropTestHost> host, string text) =>
        host.FindAll(".lyra-tree__row").Single(row => row.TextContent.Contains(text, StringComparison.Ordinal));

    [Fact]
    public void Arrows_OpenAClosedBranch_AndCloseAnOpenOne_OnlyOnce()
    {
        var host = Render<TreeDragDropTestHost>();

        Item(host, "60 - Achats").KeyDown(new KeyboardEventArgs { Key = "ArrowRight" });
        Assert.True(host.Instance.AchatsOpen);
        Item(host, "60 - Achats").KeyDown(new KeyboardEventArgs { Key = "ArrowRight" });
        Assert.True(host.Instance.AchatsOpen);

        Item(host, "60 - Achats").KeyDown(new KeyboardEventArgs { Key = "ArrowLeft" });
        Assert.False(host.Instance.AchatsOpen);
        Item(host, "60 - Achats").KeyDown(new KeyboardEventArgs { Key = "ArrowLeft" });
        Assert.False(host.Instance.AchatsOpen);
    }

    [Fact]
    public void Arrows_OnALeaf_AndOtherKeys_DoNothing()
    {
        var host = Render<TreeDragDropTestHost>();
        var markup = host.Markup;

        Item(host, "7 - Produits").KeyDown(new KeyboardEventArgs { Key = "ArrowRight" });
        Item(host, "7 - Produits").KeyDown(new KeyboardEventArgs { Key = "ArrowLeft" });
        Item(host, "7 - Produits").KeyDown(new KeyboardEventArgs { Key = "Tab" });

        Assert.Equal(markup, host.Markup);
    }

    [Theory]
    [InlineData("Enter")]
    [InlineData(" ")]
    public void EnterOrSpace_SelectsTheItem_UnlessItIsDisabled(string key)
    {
        IReadOnlyList<string> selected = [];
        RenderFragment items = builder =>
        {
            builder.OpenComponent<LyraTreeItem<string>>(0);
            builder.AddComponentParameter(1, nameof(LyraTreeItem<string>.Value), "a");
            builder.AddComponentParameter(2, nameof(LyraTreeItem<string>.Text), "A");
            builder.CloseComponent();
            builder.OpenComponent<LyraTreeItem<string>>(3);
            builder.AddComponentParameter(4, nameof(LyraTreeItem<string>.Value), "b");
            builder.AddComponentParameter(5, nameof(LyraTreeItem<string>.Text), "B");
            builder.AddComponentParameter(6, nameof(LyraTreeItem<string>.Disabled), true);
            builder.CloseComponent();
        };
        var tree = Render<LyraTree<string>>(parameters => parameters
            .Add(component => component.ChildContent, items)
            .Add(component => component.ValueChanged, values => selected = values));

        tree.FindAll(".lyra-tree__item")[1].KeyDown(new KeyboardEventArgs { Key = key });
        Assert.Empty(selected);

        tree.FindAll(".lyra-tree__item")[0].KeyDown(new KeyboardEventArgs { Key = key });
        Assert.Equal(["a"], selected);
    }

    [Fact]
    public void ItemWithoutATree_SelectsNothing_AndIgnoresTheDragGestures()
    {
        var item = Render<LyraTreeItem<string>>(parameters => parameters
            .Add(component => component.Value, "seul")
            .Add(component => component.Text, "Seul"));
        var row = item.Find(".lyra-tree__row");

        item.Find(".lyra-tree__item").KeyDown(new KeyboardEventArgs { Key = "Enter" });
        row.DragStart();
        row.DragEnter();
        row.DragLeave();
        row.Drop();
        row.DragEnd();

        Assert.Null(row.GetAttribute("draggable"));
        Assert.Equal("false", item.Find(".lyra-tree__item").GetAttribute("aria-selected"));
    }

    [Fact]
    public void LeafOpenedByItsHost_DrawsNoGroup()
    {
        var item = Render<LyraTreeItem<string>>(parameters => parameters
            .Add(component => component.Value, "feuille")
            .Add(component => component.Text, "Feuille")
            .Add(component => component.Expanded, true));

        Assert.Empty(item.FindAll("[role=group]"));
        Assert.Null(item.Find(".lyra-tree__item").GetAttribute("aria-expanded"));
    }

    [Fact]
    public void DragGesturesWithNothingDragged_ChangeNothing()
    {
        var host = Render<TreeDragDropTestHost>();

        Row(host, "7 - Produits").DragEnd();
        Row(host, "7 - Produits").DragLeave();
        Row(host, "7 - Produits").Drop();

        Assert.Empty(host.Instance.Drops);
        Assert.Empty(host.FindAll(".lyra-tree__row--drop-target"));
    }

    [Fact]
    public void DragEnteringTheSameTargetTwice_KeepsItTheTarget_AndLeavingAnotherRowKeepsIt()
    {
        var host = Render<TreeDragDropTestHost>();
        Row(host, "60 - Achats").DragStart();

        Row(host, "7 - Produits").DragEnter();
        Row(host, "7 - Produits").DragEnter();
        Row(host, "6 - Charges").DragLeave();
        Assert.Contains("lyra-tree__row--drop-target", Row(host, "7 - Produits").ClassList);

        Row(host, "7 - Produits").DragLeave();
        Assert.Empty(host.FindAll(".lyra-tree__row--drop-target"));
        Row(host, "60 - Achats").DragEnd();
        Assert.DoesNotContain("lyra-tree--dragging", host.Find(".lyra-tree").ClassList);
    }

    [Fact]
    public void FailingHandlerOfALoadOpenedByItsParameters_ReachesTheRenderer()
    {
        var item = Render<LyraTreeItem<string>>(parameters => parameters
            .Add(component => component.Value, "a")
            .Add(component => component.Text, "A")
            .Add(component => component.LoadChildren, _ => throw new InvalidOperationException("chargement"))
            .Add(component => component.OnLoadError, (Action<Exception>)(_ => throw new ArgumentException("gestionnaire"))));

        var error = Assert.Throws<ArgumentException>(() => item.Render(parameters => parameters.Add(component => component.Expanded, true)));
        Assert.Equal("gestionnaire", error.Message);
    }

    [Fact]
    public async Task ReplacedLoad_FailingAfterwards_IsNoLongerShown()
    {
        var first = new TaskCompletionSource();
        var errors = new List<Exception>();
        var item = Render<LyraTreeItem<string>>(parameters => parameters
            .Add(component => component.Value, "a")
            .Add(component => component.Text, "A")
            .Add(component => component.Expanded, true)
            .Add(component => component.LoadChildren, _ => first.Task)
            .Add(component => component.OnLoadError, exception => errors.Add(exception)));

        // A new loader replaces the running load, which then fails: its failure is not the item's.
        item.Render(parameters => parameters.Add(component => component.LoadChildren, _ => Task.CompletedTask));
        await item.InvokeAsync(() => first.SetException(new InvalidOperationException("trop tard")));

        Assert.Empty(errors);
        Assert.Empty(item.FindAll("[role=alert]"));
    }

    [Fact]
    public void SelectingAnotherItem_WithoutABinding_LeavesOneItemSelected()
    {
        RenderFragment items = builder =>
        {
            builder.OpenComponent<LyraTreeItem<string>>(0);
            builder.AddComponentParameter(1, nameof(LyraTreeItem<string>.Value), "a");
            builder.AddComponentParameter(2, nameof(LyraTreeItem<string>.Text), "A");
            builder.CloseComponent();
            builder.OpenComponent<LyraTreeItem<string>>(3);
            builder.AddComponentParameter(4, nameof(LyraTreeItem<string>.Value), "b");
            builder.AddComponentParameter(5, nameof(LyraTreeItem<string>.Text), "B");
            builder.CloseComponent();
        };
        var tree = Render<LyraTree<string>>(parameters => parameters.Add(component => component.ChildContent, items));
        string[] Selected() => [.. tree.FindAll("[role=treeitem][aria-selected=true]").Select(item => item.TextContent.Trim())];

        tree.FindAll(".lyra-tree__select")[0].Click();
        Assert.Equal(["A"], Selected());
        tree.FindAll(".lyra-tree__select")[1].Click();

        Assert.Equal(["B"], Selected());
    }

    [Fact]
    public async Task OpeningABoundBranch_LoadsItsChildrenOnce()
    {
        var pending = new TaskCompletionSource();
        var host = Render<TreeLoadTestHost>(parameters => parameters.Add(component => component.Load, (_, _) => pending.Task));

        host.Find(".lyra-tree__toggle").Click();
        await host.InvokeAsync(() => pending.SetResult());

        Assert.Equal(["a"], host.Instance.Loads);
        Assert.Contains("a", host.Instance.Open);
        Assert.Empty(host.FindAll("[role=status]"));
    }

    [Fact]
    public async Task ExpandingTheWholeTree_LoadsEachBoundBranchOnce()
    {
        var host = Render<TreeLoadTestHost>(parameters => parameters.Add(component => component.Nodes, ["a", "b"]));

        await host.InvokeAsync(() => host.Instance.Tree!.ExpandAllAsync());

        Assert.Equal(["a", "b"], host.Instance.Loads);
    }

    [Fact]
    public void RenderOfTheHost_WithACapturingLoader_DoesNotLoadAnOpenBranchAgain()
    {
        var host = Render<TreeLoadTestHost>();
        host.Find(".lyra-tree__toggle").Click();

        host.Render(parameters => parameters.Add(component => component.Label, "Archives"));
        host.Render(parameters => parameters.Add(component => component.Label, "Dossiers"));

        Assert.Equal(["a"], host.Instance.Loads);
    }

    [Fact]
    public void ItemStandingForAnotherValue_LoadsItsChildren()
    {
        var loads = new List<string>();
        Func<CancellationToken, Task> Loader(string node) => _ =>
        {
            loads.Add(node);
            return Task.CompletedTask;
        };
        var item = Render<LyraTreeItem<string>>(parameters => parameters
            .Add(component => component.Value, "a")
            .Add(component => component.Text, "A")
            .Add(component => component.Expanded, true)
            .Add(component => component.LoadChildren, Loader("a")));

        item.Render(parameters => parameters
            .Add(component => component.Value, "b")
            .Add(component => component.LoadChildren, Loader("b")));

        Assert.Equal(["a", "b"], loads);
    }
}

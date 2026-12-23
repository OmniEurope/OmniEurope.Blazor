using Bunit;
using LyraEuropa.Blazor.Components;
using Microsoft.AspNetCore.Components;

namespace LyraEuropa.Blazor.Tests;

/// <summary><see cref="LyraTreeItem{TValue}.TextContent"/>: a rich row, independent of the child items.</summary>
public sealed class TreeItemTextContentTests : LyraBunitContext
{
    [Fact]
    public void TextContent_IsTheRow_TextNamesIt_AndTheRowStillSelects()
    {
        IReadOnlyList<int> selected = [];
        var tree = Render<LyraTree<int>>(parameters => parameters
            .Add(component => component.Label, "Structure")
            .Add(component => component.ValueChanged, values => selected = values)
            .Add(component => component.ChildContent, (RenderFragment)(builder =>
            {
                builder.OpenComponent<LyraTreeItem<int>>(0);
                builder.AddComponentParameter(1, nameof(LyraTreeItem<int>.Value), 7);
                builder.AddComponentParameter(2, nameof(LyraTreeItem<int>.Text), "Article 7");
                builder.AddComponentParameter(3, nameof(LyraTreeItem<int>.TextContent), (RenderFragment)(row =>
                {
                    row.OpenElement(0, "strong");
                    row.AddContent(1, "Art. 7");
                    row.CloseElement();
                }));
                builder.CloseComponent();
            })));

        var button = tree.Find(".lyra-tree__select");
        Assert.Equal("Article 7", button.GetAttribute("aria-label"));
        Assert.Equal("Art. 7", button.QuerySelector("strong")!.TextContent);
        Assert.Null(tree.Find(".lyra-tree__item").GetAttribute("aria-expanded"));

        button.Click();

        Assert.Equal([7], selected);
    }

    [Fact]
    public void WithoutTextContent_TheRowShowsTextWithoutAnAriaLabel()
    {
        var tree = Render<LyraTree<int>>(parameters => parameters
            .Add(component => component.Label, "Structure")
            .Add(component => component.ChildContent, (RenderFragment)(builder =>
            {
                builder.OpenComponent<LyraTreeItem<int>>(0);
                builder.AddComponentParameter(1, nameof(LyraTreeItem<int>.Value), 1);
                builder.AddComponentParameter(2, nameof(LyraTreeItem<int>.Text), "Titre I");
                builder.CloseComponent();
            })));

        var button = tree.Find(".lyra-tree__select");
        Assert.Equal("Titre I", button.TextContent);
        Assert.False(button.HasAttribute("aria-label"));
    }
}

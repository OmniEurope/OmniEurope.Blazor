using Bunit;
using Microsoft.AspNetCore.Components;
using LyraEuropa.Blazor.Components;

namespace LyraEuropa.Blazor.Tests;

/// <summary>An item a tree opens by itself tells its host without losing what the host's handler throws.</summary>
public sealed class TreeItemRobustnessTests : LyraBunitContext
{
    [Fact]
    public async Task AnItemOpenedByTheTree_ReportsToItsHost_AndAFailingHandlerReachesTheRenderer()
    {
        var reported = new List<bool>();
        var items = new List<string> { "a" };
        var failing = false;
        RenderFragment Content() => builder =>
        {
            var sequence = 0;
            foreach (var name in items)
            {
                builder.OpenComponent<LyraTreeItem<string>>(sequence++);
                builder.SetKey(name);
                builder.AddComponentParameter(sequence++, nameof(LyraTreeItem<string>.Value), name);
                builder.AddComponentParameter(sequence++, nameof(LyraTreeItem<string>.Text), name);
                builder.AddComponentParameter(sequence++, nameof(LyraTreeItem<string>.ExpandedChanged),
                    EventCallback.Factory.Create<bool>(this, opened =>
                    {
                        reported.Add(opened);
                        if (failing)
                        {
                            throw new InvalidOperationException("handler failed");
                        }
                    }));
                builder.AddComponentParameter(sequence++, nameof(LyraTreeItem<string>.ChildContent), (RenderFragment)(child =>
                {
                    child.OpenComponent<LyraTreeItem<string>>(0);
                    child.AddComponentParameter(1, nameof(LyraTreeItem<string>.Value), name + "-child");
                    child.AddComponentParameter(2, nameof(LyraTreeItem<string>.Text), name + "-child");
                    child.CloseComponent();
                }));
                builder.CloseComponent();
            }
        };
        var tree = Render<LyraTree<string>>(parameters => parameters.Add(component => component.ChildContent, Content()));
        await tree.InvokeAsync(tree.Instance.ExpandAllAsync);
        reported.Clear();

        // An item rendered under a tree that was expanded as a whole opens too, and says so to its host.
        items.Add("b");
        tree.Render(parameters => parameters.Add(component => component.ChildContent, Content()));
        await Eventually.UntilAsync(() => reported.Count >= 1);
        Assert.Equal([true], reported);

        failing = true;
        items.Add("c");
        var failure = await Record.ExceptionAsync(async () =>
        {
            tree.Render(parameters => parameters.Add(component => component.ChildContent, Content()));
            await Eventually.UntilAsync(() => reported.Count >= 2);
            tree.Render(parameters => parameters.Add(component => component.Label, "Arbre"));
        });

        Assert.NotNull(failure);
        Assert.Contains("handler failed", failure.ToString(), StringComparison.Ordinal);
    }
}

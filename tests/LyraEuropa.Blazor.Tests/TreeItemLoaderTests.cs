using Bunit;
using LyraEuropa.Blazor.Components;

namespace LyraEuropa.Blazor.Tests;

/// <summary>
/// When a branch loaded on demand loads again: for other objects, even under the same value and key, and never
/// because its host rendered again around the same ones.
/// </summary>
public sealed class TreeItemLoaderTests : LyraBunitContext
{
    private static string[] Rows(IRenderedComponent<TreeRepositoryTestHost> host) =>
        [.. host.FindAll(".lyra-tree__select").Select(row => row.TextContent.Trim())];

    [Fact]
    public async Task AnotherRepositoryUnderTheSamePaths_ShowsItsFiles_AlsoAfterClosingAndReopening()
    {
        var host = Render<TreeRepositoryTestHost>();
        host.Find(".lyra-tree__toggle").Click();
        await Eventually.UntilAsync(() => Rows(host).Contains("src/file-1"));

        host.Render(parameters => parameters.Add(component => component.Repository, 2));
        await Eventually.UntilAsync(() => Rows(host).Contains("src/file-2"));
        Assert.Equal(["src/", "src/lib/", "src/file-2", "docs/"], Rows(host));

        host.Find(".lyra-tree__toggle").Click();
        host.Find(".lyra-tree__toggle").Click();
        Assert.Equal(["src/", "src/lib/", "src/file-2", "docs/"], Rows(host));
        Assert.Equal(["1:src/", "2:src/"], host.Instance.Loads);
    }

    [Fact]
    public async Task AClosedBranch_LoadsTheNewRepositoryWhenItOpensAgain()
    {
        var host = Render<TreeRepositoryTestHost>();
        host.Find(".lyra-tree__toggle").Click();
        await Eventually.UntilAsync(() => Rows(host).Contains("src/file-1"));
        host.Find(".lyra-tree__toggle").Click();

        host.Render(parameters => parameters.Add(component => component.Repository, 2));
        Assert.Equal(["1:src/"], host.Instance.Loads);
        host.Find(".lyra-tree__toggle").Click();

        await Eventually.UntilAsync(() => Rows(host).Contains("src/file-2"));
    }

    [Fact]
    public void RenderAroundTheSameObjects_LoadsOnce_AndAnotherObjectEqualToTheFirstLoadsAgain()
    {
        var loads = new List<string>();
        var item = Render<LyraTreeItem<string>>(Loader(new Entry(1, "premier")));

        item.Render(Loader(new Entry(1, "second")));
        Assert.Equal(["premier", "second"], loads);

        var kept = new Entry(1, "gardé");
        item.Render(Loader(kept));
        item.Render(Loader(kept));
        Assert.Equal(["premier", "second", "gardé"], loads);

        Action<ComponentParameterCollectionBuilder<LyraTreeItem<string>>> Loader(Entry entry) => parameters => parameters
            .Add(component => component.Value, "a")
            .Add(component => component.Text, "A")
            .Add(component => component.Expanded, true)
            .Add(component => component.LoadChildren, _ =>
            {
                loads.Add(entry.Name);
                return Task.CompletedTask;
            });
    }

    [Fact]
    public void AMethodGroup_ACachedDelegate_AndALambdaOverTheHostAlone_LoadOnce()
    {
        Func<CancellationToken, Task> cached = _ => CountAsync();
        Func<Func<CancellationToken, Task>>[] shapes = [() => LoadAsync, () => cached, () => _ => CountAsync()];
        foreach (var shape in shapes)
        {
            _count = 0;
            var item = Render<LyraTreeItem<string>>(parameters => parameters
                .Add(component => component.Value, "a")
                .Add(component => component.Text, "A")
                .Add(component => component.Expanded, true)
                .Add(component => component.LoadChildren, shape()));

            item.Render(parameters => parameters.Add(component => component.LoadChildren, shape()));

            Assert.Equal(1, _count);
        }
    }

    [Fact]
    public void ADisabledItem_SaysSo_AndTheItemsOfItsBranchDoNot()
    {
        var item = Render<LyraTreeItem<string>>(parameters => parameters
            .Add(component => component.Text, "Branche")
            .Add(component => component.Disabled, true)
            .Add(component => component.Expanded, true)
            .AddChildContent<LyraTreeItem<string>>(child => child.Add(component => component.Text, "Feuille")));

        Assert.Equal(["true", "false"], item.FindAll("[role=treeitem]").Select(row => row.GetAttribute("aria-disabled")));
    }

    [Fact]
    public void ALoaderRemovedThenGivenBack_LoadsAgain()
    {
        _count = 0;
        var item = Render<LyraTreeItem<string>>(parameters => parameters
            .Add(component => component.Value, "a")
            .Add(component => component.Text, "A")
            .Add(component => component.Expanded, true)
            .Add(component => component.LoadChildren, LoadAsync));

        item.Render(parameters => parameters.Add(component => component.LoadChildren, (Func<CancellationToken, Task>?)null));
        item.Render(parameters => parameters.Add(component => component.LoadChildren, LoadAsync));

        Assert.Equal(2, _count);
    }

    private int _count;

    private Task LoadAsync(CancellationToken token) => CountAsync();

    private Task CountAsync()
    {
        _count++;
        return Task.CompletedTask;
    }

    // Equal by its id, as entities often are: a rebuilt one is another object with nothing loaded.
    private sealed class Entry(int id, string name)
    {
        public string Name { get; } = name;

        public override bool Equals(object? other) => other is Entry entry && entry.GetHashCode() == GetHashCode();

        public override int GetHashCode() => id;
    }
}

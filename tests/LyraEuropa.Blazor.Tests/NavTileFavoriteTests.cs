using Bunit;
using LyraEuropa.Blazor.Components;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;

namespace LyraEuropa.Blazor.Tests;

/// <summary>
/// The favorite toggle of a navigation tile: drawn only when IsFavorite is set, a pressed-state button that is a
/// sibling of the link (never nested in it), and a click that reports the toggled value without navigating.
/// </summary>
public sealed class NavTileFavoriteTests : LyraBunitContext
{
    /// <summary>Renders the tile "A" to <c>/a</c>, plus the parameters <paramref name="more"/> adds.</summary>
    private IRenderedComponent<LyraNavTile> RenderTileA(Action<ComponentParameterCollectionBuilder<LyraNavTile>>? more = null) =>
        Render<LyraNavTile>(parameters =>
        {
            parameters
                .Add(component => component.Href, "/a")
                .Add(component => component.Title, "A");
            more?.Invoke(parameters);
        });

    [Fact]
    public void WithoutIsFavorite_NoToggleAndNoHost()
    {
        var tile = RenderTileA();

        Assert.Empty(tile.FindAll("button"));
        Assert.Empty(tile.FindAll(".lyra-nav-tile-host"));
        Assert.Equal("A", tile.Find("a.lyra-nav-tile .lyra-nav-tile__title").TextContent);
    }

    [Fact]
    public void Class_GoesOnTheLinkOnly_NeverOnTheHostOrTheStar()
    {
        var tile = RenderTileA(parameters => parameters
            .Add(component => component.Class, "requires-online-navigation")
            .Add(component => component.IsFavorite, false));

        Assert.Single(tile.FindAll(".requires-online-navigation"));
        Assert.True(tile.Find("a.lyra-nav-tile").ClassList.Contains("requires-online-navigation"));
        Assert.False(tile.Find(".lyra-nav-tile-host").ClassList.Contains("requires-online-navigation"));
        Assert.False(tile.Find("button.lyra-nav-tile__favorite").ClassList.Contains("requires-online-navigation"));
    }

    [Theory]
    [InlineData(true, "true", "Retirer des favoris")]
    [InlineData(false, "false", "Ajouter aux favoris")]
    public void IsFavorite_SetsAriaPressedAndTheLocalizedName(bool favorite, string pressed, string name)
    {
        var tile = RenderTileA(parameters => parameters
            .Add(component => component.IsFavorite, favorite));

        var button = tile.Find("button.lyra-nav-tile__favorite");
        Assert.Equal("button", button.GetAttribute("type"));
        Assert.Equal(pressed, button.GetAttribute("aria-pressed"));
        Assert.Equal(name, button.GetAttribute("aria-label"));
        Assert.Equal(favorite, button.ClassList.Contains("lyra-nav-tile__favorite--on"));
    }

    [Fact]
    public void TheToggle_IsASiblingOfTheLink_NotInsideIt()
    {
        var tile = RenderTileA(parameters => parameters
            .Add(component => component.IsFavorite, false));

        var anchor = tile.Find("a.lyra-nav-tile");
        var button = tile.Find("button.lyra-nav-tile__favorite");
        Assert.Empty(anchor.QuerySelectorAll("button"));
        Assert.Same(anchor.ParentElement, button.ParentElement);
        Assert.Contains("lyra-nav-tile-host", button.ParentElement!.ClassList);
    }

    [Fact]
    public void ClickingTheToggle_ReportsTheToggledValue_AndDoesNotNavigate()
    {
        var navigation = Services.GetRequiredService<NavigationManager>();
        var before = navigation.Uri;
        bool? reported = null;
        var tile = RenderTileA(parameters => parameters
            .Add(component => component.IsFavorite, false)
            .Add(component => component.IsFavoriteChanged, value => reported = value));

        tile.Find("button.lyra-nav-tile__favorite").Click();

        Assert.True(reported);
        Assert.Equal(before, navigation.Uri);
    }

    [Fact]
    public void ClickingAFavoriteTile_ReportsFalse()
    {
        bool? reported = null;
        var tile = RenderTileA(parameters => parameters
            .Add(component => component.IsFavorite, true)
            .Add(component => component.IsFavoriteChanged, value => reported = value));

        tile.Find("button.lyra-nav-tile__favorite").Click();

        Assert.False(reported);
    }

    [Fact]
    public void ADoubleWidthFavoriteTile_PutsTheSpanClassOnTheHost()
    {
        var tile = RenderTileA(parameters => parameters
            .Add(component => component.DoubleWidth, true)
            .Add(component => component.IsFavorite, false));

        Assert.Contains("lyra-tile--double", tile.Find(".lyra-nav-tile-host").ClassList);
        Assert.DoesNotContain("lyra-tile--double", tile.Find("a.lyra-nav-tile").ClassList);
    }
}

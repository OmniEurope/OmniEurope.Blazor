using Bunit;
using LyraEuropa.Blazor.Components;
using static LyraEuropa.Blazor.Tests.ShippedLookTests;

namespace LyraEuropa.Blazor.Tests;

/// <summary>
/// <see cref="LyraStatTile.WrapTitle"/>: a long caption wraps instead of shrinking and being cut. The markup is
/// rendered; the look is read from the stylesheet and the tile script.
/// </summary>
public sealed class StatTileWrapTitleTests : LyraBunitContext
{
    private const string LongTitle = "Meilleure série de bonnes réponses";

    [Fact]
    public void ByDefault_TheTileKeepsItsCaptionOnOneLine_WithoutTheWrapClass()
    {
        var tile = Render<LyraStatTile>(parameters => parameters
            .Add(component => component.Title, LongTitle)
            .Add(component => component.Value, "42"));

        Assert.False(tile.Instance.WrapTitle);
        Assert.DoesNotContain("lyra-stat-tile--wrap", tile.Find(".lyra-stat-tile").ClassList);
    }

    [Fact]
    public void WrapTitle_AddsTheWrapClassToTheRootInEveryElementKind()
    {
        var plain = Render<LyraStatTile>(parameters => parameters
            .Add(component => component.Title, LongTitle)
            .Add(component => component.WrapTitle, true));
        var button = Render<LyraStatTile>(parameters => parameters
            .Add(component => component.Title, LongTitle)
            .Add(component => component.WrapTitle, true)
            .Add(component => component.OnClick, () => { }));
        var link = Render<LyraStatTile>(parameters => parameters
            .Add(component => component.Title, LongTitle)
            .Add(component => component.WrapTitle, true)
            .Add(component => component.Href, "/a")
            .Add(component => component.DoubleWidth, true));

        Assert.Contains("lyra-stat-tile--wrap", plain.Find("div.lyra-stat-tile").ClassList);
        Assert.Contains("lyra-stat-tile--wrap", button.Find("button.lyra-stat-tile").ClassList);
        var anchor = link.Find("a.lyra-stat-tile").ClassList;
        Assert.Contains("lyra-stat-tile--wrap", anchor);
        Assert.Contains("lyra-tile--double", anchor);
        Assert.Equal(LongTitle, plain.Find(".lyra-stat-tile__label").TextContent);
        Assert.Empty(plain.FindAll("[style]"));
    }

    [Fact]
    public void WrapTitle_LetsTheCaptionWrapAtItsNormalSize_EvenWithAFitMarkLeftOver()
    {
        var wrapped = Body(".lyra-stat-tile--wrap .lyra-stat-tile__label,\n.lyra-stat-tile--wrap .lyra-stat-tile__label[data-fit]");

        Assert.Equal("normal", Value(wrapped, "white-space"));
        Assert.Equal("clip", Value(wrapped, "text-overflow"));
        Assert.Equal("visible", Value(wrapped, "overflow"));
        Assert.Equal("anywhere", Value(wrapped, "overflow-wrap"));
        Assert.Equal(Value(Body(".lyra-stat-tile__label"), "font-size"), Value(wrapped, "font-size"));
        // The default caption is still the one-line one.
        Assert.Equal("nowrap", Value(Body(".lyra-stat-tile__label"), "white-space"));
    }

    [Fact]
    public void ATileGrid_StillGivesEveryTheSameHeight_SoAWrappingTileRaisesItsNeighbours()
    {
        Assert.Equal("1fr", Value(Body(".lyra-tile-grid"), "grid-auto-rows"));
        Assert.Contains("block-size: 100%", Rules().First(rule => rule.Selector.StartsWith(".lyra-tile-grid > :is(", StringComparison.Ordinal)
            && rule.Selector.Contains(".lyra-stat-tile", StringComparison.Ordinal)).Body, StringComparison.Ordinal);
    }

    [Fact]
    public void TheTileScript_LeavesAWrappingCaptionAloneAndWatchesItsClass()
    {
        var script = File.ReadAllText(Path.Combine(RepositoryRoot(), "src", "LyraEuropa.Blazor", "wwwroot", "lyra-stat-tile.js"));

        Assert.Contains("classList.contains('lyra-stat-tile--wrap')", script, StringComparison.Ordinal);
        Assert.Contains("attributeFilter: ['class']", script, StringComparison.Ordinal);
    }
}

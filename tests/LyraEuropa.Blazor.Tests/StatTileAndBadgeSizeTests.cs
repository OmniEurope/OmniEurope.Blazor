using Bunit;
using LyraEuropa.Blazor.Components;
using static LyraEuropa.Blazor.Tests.ShippedLookTests;

namespace LyraEuropa.Blazor.Tests;

/// <summary>
/// Recette R-25: <see cref="LyraStatTile.Size"/> and <see cref="LyraBadge.Size"/> (modifier classes, none for
/// Medium) and the fit of the stat tile value (a data-fit mark written by the tile script, a stylesheet that
/// never cuts the value with an ellipsis). The markup is rendered; the look is read from the stylesheet and the
/// script; the fit in a real page is measured by the showcase probe.
/// </summary>
public sealed class StatTileAndBadgeSizeTests : LyraBunitContext
{
    [Fact]
    public void AStatTile_IsTheStandardSizeByDefault_WithNoSizeClass()
    {
        var tile = Render<LyraStatTile>(parameters => parameters.Add(component => component.Title, "Updated").Add(component => component.Value, "42"));

        Assert.Equal(LyraControlSize.Medium, tile.Instance.Size);
        var classes = tile.Find(".lyra-stat-tile").ClassList;
        Assert.DoesNotContain("lyra-stat-tile--small", classes);
        Assert.DoesNotContain("lyra-stat-tile--large", classes);
    }

    [Theory]
    [InlineData(LyraControlSize.Small, "lyra-stat-tile--small")]
    [InlineData(LyraControlSize.Large, "lyra-stat-tile--large")]
    public void AStatTileWithASize_CarriesTheClassOfThatSize_InEveryElementKind_AndNoInlineStyle(LyraControlSize size, string expected)
    {
        var plain = Render<LyraStatTile>(parameters => parameters.Add(component => component.Title, "A").Add(component => component.Size, size));
        var button = Render<LyraStatTile>(parameters => parameters.Add(component => component.Title, "A").Add(component => component.Size, size).Add(component => component.OnClick, () => { }));
        var link = Render<LyraStatTile>(parameters => parameters.Add(component => component.Title, "A").Add(component => component.Size, size).Add(component => component.Href, "/a"));

        Assert.Contains(expected, plain.Find("div.lyra-stat-tile").ClassList);
        Assert.Contains(expected, button.Find("button.lyra-stat-tile").ClassList);
        Assert.Contains(expected, link.Find("a.lyra-stat-tile").ClassList);
        Assert.Empty(plain.FindAll("[style]"));
    }

    [Fact]
    public void TheStatTileSizes_SetThePaddingAndTheSizeTheValueStartsFrom()
    {
        Assert.Equal("1.375rem", Value(Body(".lyra-stat-tile"), "--lyra-stat-tile-value-size"));
        Assert.Equal("1.125rem", Value(Body(".lyra-stat-tile--small"), "--lyra-stat-tile-value-size"));
        Assert.Equal("1.75rem", Value(Body(".lyra-stat-tile--large"), "--lyra-stat-tile-value-size"));
        Assert.Equal("var(--lyra-stat-tile-value-size)", Value(Body(".lyra-stat-tile__value"), "font-size"));
        Assert.Contains("padding-block", Body(".lyra-stat-tile--small"), StringComparison.Ordinal);
        Assert.Contains("padding-block", Body(".lyra-stat-tile--large"), StringComparison.Ordinal);
    }

    [Fact]
    public void TheStatTileValue_IsNeverCutWithAnEllipsis_ItShrinksThenWraps()
    {
        var value = Body(".lyra-stat-tile__value");
        Assert.Equal("clip", Value(value, "text-overflow"));
        Assert.Equal("nowrap", Value(value, "white-space"));

        // Three smaller sizes, none under the floor, then the wrapping state at the smallest size.
        foreach (var step in new[] { "shrink-1", "shrink-2" })
        {
            Assert.StartsWith("max(0.8125rem,", Value(Body($".lyra-stat-tile__value[data-fit=\"{step}\"]"), "font-size"), StringComparison.Ordinal);
        }

        var smallest = Value(Body(".lyra-stat-tile__value[data-fit=\"shrink-3\"],\n.lyra-stat-tile__value[data-fit=\"wrap\"]"), "font-size");
        Assert.StartsWith("max(0.8125rem,", smallest, StringComparison.Ordinal);
        var wrap = Body(".lyra-stat-tile__value[data-fit=\"wrap\"]");
        Assert.Equal("normal", Value(wrap, "white-space"));
        Assert.Equal("visible", Value(wrap, "overflow"));
        Assert.Equal("anywhere", Value(wrap, "overflow-wrap"));
        Assert.DoesNotContain("ellipsis", Css.Split("lyra-stat-tile__value", 2)[1].Split("lyra-stat-tile__label", 2)[0], StringComparison.Ordinal);
    }

    [Fact]
    public void TheTileScript_FitsTheValueWithTheStepsTheStylesheetWrites_AndLendsItNoTooltip()
    {
        var script = File.ReadAllText(Path.Combine(RepositoryRoot(), "src", "LyraEuropa.Blazor", "wwwroot", "lyra-stat-tile.js"));

        Assert.Contains("['shrink-1', 'shrink-2', 'shrink-3', 'wrap']", script, StringComparison.Ordinal);
        Assert.Contains("'.lyra-stat-tile__value'", script, StringComparison.Ordinal);
        Assert.DoesNotContain("value.setAttribute('title'", script, StringComparison.Ordinal);
    }

    [Fact]
    public void ABadge_IsTheStandardSizeByDefault_WithNoSizeClass()
    {
        var badge = Render<LyraBadge>(parameters => parameters.AddChildContent("A"));

        Assert.Equal(LyraControlSize.Medium, badge.Instance.Size);
        var classes = badge.Find(".lyra-badge").ClassList;
        Assert.DoesNotContain("lyra-badge--small", classes);
        Assert.DoesNotContain("lyra-badge--large", classes);
    }

    [Theory]
    [InlineData(LyraControlSize.Small, "lyra-badge--small")]
    [InlineData(LyraControlSize.Large, "lyra-badge--large")]
    public void ABadgeWithASize_CarriesTheClassOfThatSize_InEveryElementKind_AndNoInlineStyle(LyraControlSize size, string expected)
    {
        var plain = Render<LyraBadge>(parameters => parameters.Add(component => component.Size, size).AddChildContent("A"));
        var button = Render<LyraBadge>(parameters => parameters.Add(component => component.Size, size).Add(component => component.OnClick, () => { }).AddChildContent("A"));
        var link = Render<LyraBadge>(parameters => parameters.Add(component => component.Size, size).Add(component => component.Href, "/a").AddChildContent("A"));

        Assert.Contains(expected, plain.Find("span.lyra-badge").ClassList);
        Assert.Contains(expected, button.Find("button.lyra-badge").ClassList);
        Assert.Contains(expected, link.Find("a.lyra-badge").ClassList);
        Assert.Empty(plain.FindAll("[style]"));
    }

    [Fact]
    public void TheBadgeSizes_SetTheBadgeHeightAndTheFontSize()
    {
        var small = Body(".lyra-badge--small");
        var large = Body(".lyra-badge--large");

        Assert.Equal("calc(var(--lyra-control-height) - 0.625rem)", Value(small, "--lyra-badge-height"));
        Assert.Equal("calc(var(--lyra-control-height) + 0.25rem)", Value(large, "--lyra-badge-height"));
        Assert.Contains("--lyra-control-font) - 0.1875rem", Value(small, "font-size"), StringComparison.Ordinal);
        Assert.Contains("--lyra-control-font) + 0.25rem", Value(large, "font-size"), StringComparison.Ordinal);
    }
}

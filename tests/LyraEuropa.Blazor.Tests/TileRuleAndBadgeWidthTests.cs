using Bunit;
using Microsoft.AspNetCore.Components;
using LyraEuropa.Blazor.Components;

namespace LyraEuropa.Blazor.Tests;

/// <summary>
/// Three requests of a client application: a common width for the badges of a column (R1-23), one size rule
/// for every tile of a grid of tiles (R1-20) and a visible check box on the selectable cards that bind
/// several choices (R2-4). The markup and the shipped rules are proved here; the measured sizes are proved
/// in a real browser (see the showcase).
/// </summary>
public sealed class TileRuleAndBadgeWidthTests : LyraBunitContext
{
    private enum RunState
    {
        Failed,
        Succeeded
    }

    private static readonly LyraStatusMap<RunState> RunStates = new()
    {
        { RunState.Failed, LyraTone.Danger, "Échoué", LyraIconName.Error },
        { RunState.Succeeded, LyraTone.Success, "Succès", LyraIconName.CheckCircle }
    };

    // ---- R1-23: the badge width ---------------------------------------------------------------

    [Fact]
    public void ABadge_KeepsTheWidthOfItsContent_UnlessAStepIsAsked()
    {
        var badge = Render<LyraBadge>(parameters => parameters.AddChildContent("Échoué"));

        Assert.Equal(LyraBadgeWidth.Auto, badge.Instance.Width);
        Assert.DoesNotContain("lyra-badge--width", badge.Find(".lyra-badge").ClassName, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(LyraBadgeWidth.Small, "lyra-badge--width-small")]
    [InlineData(LyraBadgeWidth.Medium, "lyra-badge--width-medium")]
    [InlineData(LyraBadgeWidth.Large, "lyra-badge--width-large")]
    public void ABadgeWithAStep_CarriesTheClassOfThatStep_AndNoInlineStyle(LyraBadgeWidth width, string expected)
    {
        var badge = Render<LyraBadge>(parameters => parameters.Add(component => component.Width, width).AddChildContent("SPF"));

        var element = badge.Find(".lyra-badge");
        Assert.Contains(expected, element.ClassList);
        Assert.False(element.HasAttribute("style"));
    }

    [Fact]
    public void AnIconOnlyBadge_StaysASquare_WhateverTheStep()
    {
        var badge = Render<LyraBadge>(parameters => parameters
            .Add(component => component.Width, LyraBadgeWidth.Large)
            .Add(component => component.Icon, (RenderFragment)(builder => builder.AddContent(0, "i"))));

        Assert.Contains("lyra-badge--icon", badge.Find(".lyra-badge").ClassList);
        Assert.DoesNotContain("lyra-badge--width", badge.Find(".lyra-badge").ClassName, StringComparison.Ordinal);
    }

    [Fact]
    public void AStatusBadge_PassesItsStepToItsBadge_SoAColumnOfStatusWordsLinesUp()
    {
        var failed = Render<LyraStatusBadge<RunState>>(parameters => parameters
            .Add(component => component.Value, RunState.Failed)
            .Add(component => component.Map, RunStates)
            .Add(component => component.Width, LyraBadgeWidth.Medium));
        var succeeded = Render<LyraStatusBadge<RunState>>(parameters => parameters
            .Add(component => component.Value, RunState.Succeeded)
            .Add(component => component.Map, RunStates)
            .Add(component => component.Width, LyraBadgeWidth.Medium));
        var plain = Render<LyraStatusBadge<RunState>>(parameters => parameters
            .Add(component => component.Value, RunState.Failed)
            .Add(component => component.Map, RunStates));

        Assert.Contains("lyra-badge--width-medium", failed.Find(".lyra-badge").ClassList);
        Assert.Contains("lyra-badge--width-medium", succeeded.Find(".lyra-badge").ClassList);
        Assert.DoesNotContain("lyra-badge--width", plain.Find(".lyra-badge").ClassName, StringComparison.Ordinal);
    }

    [Fact]
    public void TheWidthSteps_AreFloorsInEmOfTheBadgeText_ThatAHostCanRetune()
    {
        // A floor (min-inline-size), never a fixed width: a longer text widens its badge and nothing is cut.
        foreach (var (step, fallback) in new[] { ("small", "5.5em"), ("medium", "7.5em"), ("large", "10em") })
        {
            var body = ShippedLookTests.Body($".lyra-badge--width-{step}");
            Assert.Equal($"var(--lyra-badge-width-{step}, {fallback})", ShippedLookTests.Value(body, "min-inline-size"));
            Assert.DoesNotContain("max-inline-size", body, StringComparison.Ordinal);
            Assert.DoesNotMatch(@"(?:^|[;{\s])(?:inline-size|width)\s*:", body);
        }

        // The steps come after the badge rule that sets its own floor, so they win over it.
        var css = ShippedLookTests.Css;
        Assert.True(
            css.IndexOf(".lyra-badge--width-small", StringComparison.Ordinal) > css.IndexOf("min-width: var(--lyra-badge-height)", StringComparison.Ordinal),
            "The width steps must follow the base badge rule.");
    }

    // ---- R1-20: the tile rule -----------------------------------------------------------------

    [Fact]
    public void ATileGrid_HasFourEqualColumnsAndTheMediumGapByDefault()
    {
        var grid = Render<LyraTileGrid>(parameters => parameters.AddChildContent("<div>a</div>"));

        var element = grid.Find(".lyra-tile-grid");
        Assert.Contains("lyra-tile-grid--columns-4", element.ClassList);
        Assert.Contains("lyra-tile-grid--gap-md", element.ClassList);
        Assert.False(element.HasAttribute("style"));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(3)]
    [InlineData(6)]
    public void ATileGrid_TakesBetweenOneAndSixColumns(int columns)
    {
        var grid = Render<LyraTileGrid>(parameters => parameters
            .Add(component => component.Columns, columns)
            .Add(component => component.Gap, LyraSpacing.Large)
            .AddChildContent("<div>a</div>"));

        Assert.Contains($"lyra-tile-grid--columns-{columns}", grid.Find(".lyra-tile-grid").ClassList);
        Assert.Contains("lyra-tile-grid--gap-lg", grid.Find(".lyra-tile-grid").ClassList);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(7)]
    [InlineData(-1)]
    public void ATileGrid_RefusesAColumnCountOutsideOneToSix(int columns)
    {
        var exception = Assert.Throws<ArgumentOutOfRangeException>(() => Render<LyraTileGrid>(parameters => parameters
            .Add(component => component.Columns, columns)
            .AddChildContent("<div>a</div>")));

        Assert.Equal("Columns", exception.ParamName);
    }

    [Fact]
    public void EveryTile_MarksItselfDoubleWidth_AndOnlyWhenAsked()
    {
        var card = Render<LyraCard>(parameters => parameters.Add(component => component.ChildContent, "x").Add(component => component.DoubleWidth, true));
        var selectable = Render<LyraSelectableCard>(parameters => parameters.Add(component => component.Title, "Linux").Add(component => component.DoubleWidth, true));
        var stat = Render<LyraStatTile>(parameters => parameters.Add(component => component.Title, "Jetons").Add(component => component.DoubleWidth, true));
        var statButton = Render<LyraStatTile>(parameters => parameters.Add(component => component.Title, "Jetons").Add(component => component.OnClick, () => { }).Add(component => component.DoubleWidth, true));
        var nav = this.RenderDoubleNavTile();

        Assert.Contains("lyra-tile--double", card.Find(".lyra-card").ClassList);
        Assert.Contains("lyra-tile--double", selectable.Find(".lyra-selectable-card").ClassList);
        Assert.Contains("lyra-tile--double", stat.Find(".lyra-stat-tile").ClassList);
        Assert.Contains("lyra-tile--double", statButton.Find(".lyra-stat-tile").ClassList);
        Assert.Contains("lyra-tile--double", nav.Find(".lyra-nav-tile").ClassList);

        var single = Render<LyraNavTile>(parameters => parameters.Add(component => component.Href, "/a").Add(component => component.Title, "A"));
        Assert.DoesNotContain("lyra-tile--double", single.Find(".lyra-nav-tile").ClassList);
    }

    [Fact]
    public void ATileGrid_KeepsTheTilesAsItsDirectChildren_SoTheRuleReachesThem()
    {
        var grid = Render<LyraTileGrid>(parameters => parameters.AddChildContent<LyraNavTile>(tile => tile
            .Add(component => component.Href, "/a")
            .Add(component => component.Title, "A")));

        Assert.Equal("a", grid.Find(".lyra-tile-grid").FirstElementChild!.TagName.ToLowerInvariant());
    }

    [Fact]
    public void ACardGroupInColumns_BecomesATileGrid_AndWithoutColumnsStaysAStack()
    {
        var stacked = RenderGroup(columns: null);
        var tiled = RenderGroup(columns: 2);

        Assert.DoesNotContain("lyra-tile-grid", stacked.Find(".lyra-selectable-card-group").ClassName, StringComparison.Ordinal);
        var element = tiled.Find(".lyra-selectable-card-group");
        Assert.Contains("lyra-tile-grid", element.ClassList);
        Assert.Contains("lyra-tile-grid--columns-2", element.ClassList);
        Assert.Throws<ArgumentOutOfRangeException>(() => RenderGroup(columns: 7));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void ACardGroupInColumns_RefusesAColumnCountBelowOne(int columns)
    {
        var exception = Assert.Throws<ArgumentOutOfRangeException>(() => RenderGroup(columns));

        Assert.Equal("Columns", exception.ParamName);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(6)]
    public void ACardGroupInColumns_AcceptsTheBoundsOfOneAndSix(int columns)
    {
        var group = RenderGroup(columns);

        Assert.Contains($"lyra-tile-grid--columns-{columns}", group.Find(".lyra-selectable-card-group").ClassList);
    }

    [Fact]
    public void TheTileRule_GivesEqualColumns_OneRowHeight_AndADoubleTileTwoColumns()
    {
        var grid = ShippedLookTests.Body(".lyra-tile-grid");
        // Every row is as tall as the tallest tile of the grid: the same height for all.
        Assert.Equal("1fr", ShippedLookTests.Value(grid, "grid-auto-rows"));
        Assert.Equal("grid", ShippedLookTests.Value(grid, "display"));
        Assert.Equal("minmax(0, 1fr)", ShippedLookTests.Value(grid, "grid-template-columns"));

        var wide = ShippedLookTests.Rules().Where(rule => rule.Selector == ".lyra-tile-grid").Select(rule => rule.Body).ToArray();
        Assert.Contains(wide, body => body.Contains("repeat(var(--lyra-tile-columns-sm), minmax(0, 1fr))", StringComparison.Ordinal));
        Assert.Contains(wide, body => body.Contains("repeat(var(--lyra-tile-columns), minmax(0, 1fr))", StringComparison.Ordinal));
        Assert.Equal("span 2", ShippedLookTests.Value(ShippedLookTests.Body(".lyra-tile-grid > .lyra-tile--double"), "grid-column"));
        // A grid of one column never opens an implicit column for a double tile.
        Assert.Equal("auto", ShippedLookTests.Value(ShippedLookTests.Body(".lyra-tile-grid--columns-1 > .lyra-tile--double"), "grid-column"));
    }

    [Fact]
    public void ATileGrid_HasEqualHeightsByDefault_AndEmitsNoNaturalHeightsClass()
    {
        var grid = Render<LyraTileGrid>(parameters => parameters.AddChildContent("<div>a</div>"));

        Assert.True(grid.Instance.EqualHeights);
        Assert.DoesNotContain("lyra-tile-grid--natural-heights", grid.Find(".lyra-tile-grid").ClassName, StringComparison.Ordinal);
    }

    [Fact]
    public void ATileGridWithEqualHeightsOff_EmitsTheNaturalHeightsClass_AndKeepsItsColumnsAndGap()
    {
        var grid = Render<LyraTileGrid>(parameters => parameters
            .Add(component => component.EqualHeights, false)
            .Add(component => component.Columns, 3)
            .AddChildContent("<div>a</div>"));

        var element = grid.Find(".lyra-tile-grid");
        Assert.Contains("lyra-tile-grid--natural-heights", element.ClassList);
        Assert.Contains("lyra-tile-grid--columns-3", element.ClassList);
        Assert.Contains("lyra-tile-grid--gap-md", element.ClassList);
        Assert.False(element.HasAttribute("style"));

        grid.Render(parameters => parameters.Add(component => component.EqualHeights, true));
        Assert.DoesNotContain("lyra-tile-grid--natural-heights", grid.Find(".lyra-tile-grid").ClassName, StringComparison.Ordinal);
    }

    [Fact]
    public void TheNaturalHeightsRule_LetsRowsAndTilesTakeTheirOwnHeight_AndFollowsTheEqualHeightsRule()
    {
        var css = ShippedLookTests.Css;
        var grid = ShippedLookTests.Body(".lyra-tile-grid--natural-heights");
        Assert.Equal("auto", ShippedLookTests.Value(grid, "grid-auto-rows"));
        Assert.Equal("start", ShippedLookTests.Value(grid, "align-items"));

        var tiles = ShippedLookTests.Body(".lyra-tile-grid--natural-heights > :is(.lyra-card, .lyra-selectable-card, .lyra-stat-tile, .lyra-fact-tile, .lyra-nav-tile)");
        Assert.Equal("auto", ShippedLookTests.Value(tiles, "block-size"));

        // Same specificity as the equal-heights rules: the natural-heights ones must come after to win.
        Assert.True(
            css.IndexOf(".lyra-tile-grid--natural-heights {", StringComparison.Ordinal) > css.IndexOf(".lyra-tile-grid {", StringComparison.Ordinal),
            "The natural heights rule must follow the base grid rule.");
        Assert.True(
            css.IndexOf(".lyra-tile-grid--natural-heights > :is(", StringComparison.Ordinal) > css.IndexOf(".lyra-tile-grid > :is(", StringComparison.Ordinal),
            "The natural heights tile rule must follow the equal heights tile rule.");
    }

    [Fact]
    public void TheTileRule_NeverLetsAContentSpill()
    {
        var tiles = ShippedLookTests.Body(".lyra-tile-grid > :is(.lyra-card, .lyra-selectable-card, .lyra-stat-tile, .lyra-fact-tile, .lyra-nav-tile)");
        Assert.Equal("100%", ShippedLookTests.Value(tiles, "block-size"));
        Assert.Equal("0", ShippedLookTests.Value(tiles, "min-inline-size"));
        Assert.Equal("0", ShippedLookTests.Value(tiles, "min-block-size"));
        Assert.Equal("border-box", ShippedLookTests.Value(tiles, "box-sizing"));
        // A card keeps its header and footer and scrolls its body; the other tiles wrap or cut their words.
        Assert.Equal("auto", ShippedLookTests.Value(ShippedLookTests.Body(".lyra-tile-grid > .lyra-card > .lyra-card__body"), "overflow"));
        Assert.Equal("anywhere", ShippedLookTests.Value(ShippedLookTests.Body(".lyra-selectable-card"), "overflow-wrap"));
        Assert.Equal("anywhere", ShippedLookTests.Value(ShippedLookTests.Body(".lyra-nav-tile__title"), "overflow-wrap"));
        Assert.Contains("overflow: hidden", ShippedLookTests.Body(".lyra-stat-tile__value"), StringComparison.Ordinal);
        Assert.Contains("overflow: hidden", ShippedLookTests.Body(".lyra-stat-tile__label"), StringComparison.Ordinal);
        Assert.Equal("anywhere", ShippedLookTests.Value(ShippedLookTests.Body(".lyra-stat-tile__detail"), "overflow-wrap"));
    }

    [Fact]
    public void TheTileGrid_FollowsTheBreakpointsOfTheColumns()
    {
        var css = ShippedLookTests.Css;
        var small = css.IndexOf("@media (min-width: 40rem) {\n    .lyra-tile-grid", StringComparison.Ordinal);
        var medium = css.IndexOf("@media (min-width: 64rem) {\n    .lyra-tile-grid", StringComparison.Ordinal);

        Assert.True(small >= 0, "The two-column breakpoint (40rem) of the tile grid is missing.");
        Assert.True(medium > small, "The full-width breakpoint (64rem) of the tile grid must follow the 40rem one.");
    }

    // ---- R2-4: the visible check box of a check box card --------------------------------------

    [Fact]
    public void ACheckBoxCard_DrawsADecorativeBox_ThatIsNeitherAControlNorAnnounced()
    {
        var card = Render<LyraSelectableCard>(parameters => parameters
            .Add(component => component.Title, "Docker")
            .Add(component => component.Multiple, true)
            .Add(component => component.Value, true));

        var button = card.Find("button.lyra-selectable-card");
        var box = button.QuerySelector(".lyra-selectable-card__box");
        Assert.NotNull(box);
        Assert.Equal("true", box.GetAttribute("aria-hidden"));
        Assert.False(box.HasAttribute("tabindex"));
        Assert.False(box.HasAttribute("role"));
        // One control, announced once: the card is the checkbox, the box is not a second one.
        Assert.Equal("checkbox", button.GetAttribute("role"));
        Assert.Equal("true", button.GetAttribute("aria-checked"));
        Assert.Empty(card.FindAll("input, [role=checkbox]:not(button)"));
        Assert.Single(card.FindAll("[tabindex], button, a, input"));
        // The box adds no text to the accessible name.
        Assert.Equal(string.Empty, box.TextContent);
    }

    [Fact]
    public void TheBox_FollowsTheChoice_AndAClickOnItIsAClickOnTheCard()
    {
        var picked = new List<bool>();
        var card = Render<LyraSelectableCard>(parameters => parameters
            .Add(component => component.Title, "Docker")
            .Add(component => component.Multiple, true)
            .Add(component => component.Value, false)
            .Add(component => component.ValueChanged, value => picked.Add(value)));

        Assert.DoesNotContain("lyra-selectable-card--selected", card.Find("button").ClassList);
        card.Find(".lyra-selectable-card__box").Click();
        Assert.Equal([true], picked);

        card.Render(parameters => parameters.Add(component => component.Value, true));
        Assert.Contains("lyra-selectable-card--selected", card.Find("button").ClassList);
        Assert.Equal("true", card.Find("button").GetAttribute("aria-checked"));
        Assert.Single(card.FindAll(".lyra-selectable-card__box"));
    }

    [Fact]
    public void ARadioCard_NeverDrawsABox_AndShowCheckBoxFalseRemovesIt()
    {
        var radio = Render<LyraSelectableCard>(parameters => parameters.Add(component => component.Title, "Linux"));
        var plain = Render<LyraSelectableCard>(parameters => parameters
            .Add(component => component.Title, "Docker")
            .Add(component => component.Multiple, true)
            .Add(component => component.ShowCheckBox, false));

        Assert.Empty(radio.FindAll(".lyra-selectable-card__box"));
        Assert.Empty(plain.FindAll(".lyra-selectable-card__box"));
        Assert.Equal("checkbox", plain.Find("button").GetAttribute("role"));
    }

    [Fact]
    public void ACheckBoxGroup_DrawsTheBoxOnEveryCard_AndTheGroupDecidesForItsCards()
    {
        IReadOnlyList<string> value = ["linux"];
        var group = Render<LyraSelectableCardGroup<string, IReadOnlyList<string>>>(parameters => parameters
            .Add(component => component.Options, [new LyraOption<string>("linux", "Linux"), new LyraOption<string>("bsd", "BSD")])
            .Add(component => component.Multiple, true)
            .Add(component => component.Value, value)
            .Add(component => component.ValueExpression, () => value));

        Assert.Equal(2, group.FindAll(".lyra-selectable-card__box").Count);
        var cards = group.FindAll("button.lyra-selectable-card");
        Assert.Contains("lyra-selectable-card--selected", cards[0].ClassList);
        Assert.DoesNotContain("lyra-selectable-card--selected", cards[1].ClassList);
        Assert.All(cards, card => Assert.Equal("checkbox", card.GetAttribute("role")));

        group.Render(parameters => parameters.Add(component => component.ShowCheckBox, false));
        Assert.Empty(group.FindAll(".lyra-selectable-card__box"));

        var radio = Render<LyraSelectableCardGroup<string, string?>>(parameters => parameters
            .Add(component => component.Options, [new LyraOption<string>("linux", "Linux")])
            .Add(component => component.Value, "linux")
            .Add(component => component.ValueExpression, () => _bound));
        Assert.Empty(radio.FindAll(".lyra-selectable-card__box"));
    }

    [Fact]
    public void TheBoxRule_KeepsOneSizeWhetherCheckedOrNot_AndPaintsTheAccentWhenChosen()
    {
        var box = ShippedLookTests.Body(".lyra-selectable-card__box");
        Assert.Equal("var(--lyra-check-size)", ShippedLookTests.Value(box, "block-size"));
        Assert.Equal("var(--lyra-check-size)", ShippedLookTests.Value(box, "inline-size"));

        var selected = ShippedLookTests.Body(".lyra-selectable-card--selected .lyra-selectable-card__box");
        Assert.Equal("var(--lyra-color-accent-fill)", ShippedLookTests.Value(selected, "background"));
        Assert.DoesNotContain("block-size", selected, StringComparison.Ordinal);
        Assert.DoesNotContain("border-width", selected, StringComparison.Ordinal);
        Assert.Equal("0", ShippedLookTests.Value(ShippedLookTests.Body(".lyra-selectable-card__box::before"), "opacity"));
        Assert.Equal("1", ShippedLookTests.Value(ShippedLookTests.Body(".lyra-selectable-card--selected .lyra-selectable-card__box::before"), "opacity"));
    }

    [Fact]
    public void ACard_PutsTheBoxIconAndTitleOnTheFirstLine_AndTheTextBelowOutsideThatLine()
    {
        var card = Render<LyraSelectableCard>(parameters => parameters
            .Add(component => component.Title, "Docker")
            .Add(component => component.Description, "Container runtime")
            .Add(component => component.Multiple, true)
            .Add(component => component.Icon, builder => builder.AddContent(0, "★"))
            .Add(component => component.ChildContent, builder => builder.AddContent(0, "More")));

        var button = card.Find("button.lyra-selectable-card");
        var head = button.QuerySelector(":scope > .lyra-selectable-card__head");
        Assert.NotNull(head);
        Assert.Equal(
            ["lyra-selectable-card__box", "lyra-selectable-card__icon", "lyra-selectable-card__title"],
            head.Children.Select(child => child.ClassName).ToArray());
        // The description and the extra content are siblings of the head, so they start at the card edge.
        Assert.Equal(
            ["lyra-selectable-card__head", "lyra-selectable-card__description", "lyra-selectable-card__extra"],
            button.Children.Select(child => child.ClassName).ToArray());
        Assert.All(button.QuerySelectorAll("*"), element => Assert.Equal("span", element.LocalName));
        // The accessible name reads the title, then the description.
        Assert.Equal("★Docker", head.TextContent);
        Assert.Equal("★DockerContainer runtimeMore", button.TextContent);
    }

    [Fact]
    public void ACardWithoutDescriptionOrExtra_RendersTheHeadOnly()
    {
        var card = Render<LyraSelectableCard>(parameters => parameters.Add(component => component.Title, "Linux"));

        Assert.Equal(["lyra-selectable-card__head"], card.Find("button").Children.Select(child => child.ClassName).ToArray());
    }

    [Fact]
    public void TheCardRule_IsAOneColumnGrid_WithTheHeadOnOneCentredLine()
    {
        var card = ShippedLookTests.Body(".lyra-selectable-card");
        Assert.Equal("grid", ShippedLookTests.Value(card, "display"));
        Assert.Equal("minmax(0, 1fr)", ShippedLookTests.Value(card, "grid-template-columns"));
        Assert.Equal("start", ShippedLookTests.Value(card, "align-content"));
        Assert.Equal("flex", ShippedLookTests.Value(ShippedLookTests.Body(".lyra-selectable-card__head"), "display"));
        Assert.Equal("center", ShippedLookTests.Value(ShippedLookTests.Body(".lyra-selectable-card__head"), "align-items"));
    }

    private readonly string? _bound = null;

    private IRenderedComponent<LyraSelectableCardGroup<string, string?>> RenderGroup(int? columns) =>
        Render<LyraSelectableCardGroup<string, string?>>(parameters => parameters
            .Add(component => component.Options, [new LyraOption<string>("a", "A"), new LyraOption<string>("b", "B")])
            .Add(component => component.Columns, columns)
            .Add(component => component.Value, "a")
            .Add(component => component.ValueExpression, () => _bound));
}

using Bunit;
using Microsoft.AspNetCore.Components;
using LyraEuropa.Blazor.Components;

namespace LyraEuropa.Blazor.Tests;

/// <summary>
/// The fact tile (<see cref="LyraFactTile"/> and <see cref="LyraFactTileRow"/>): its structure (the title and its
/// alignment, three cells per row in a fixed order, a link value), the whole-tile link or button it shares with
/// <see cref="LyraStatTile"/>, its place in an <see cref="LyraTileGrid"/>, the small badge, the cut label and value read
/// whole in the package tooltip, and the shipped rules that line the columns up. The markup and the rules are proved
/// here; the measured alignment and the heights are proved by the showcase probe in a real browser.
/// </summary>
public sealed class FactTileTests : LyraBunitContext
{
    private static RenderFragment Text(string text) => builder => builder.AddContent(0, text);

    private IRenderedComponent<LyraFactTile> RenderTile(Action<ComponentParameterCollectionBuilder<LyraFactTile>>? configure = null) =>
        Render<LyraFactTile>(parameters =>
        {
            parameters.Add(component => component.Title, "Source");
            configure?.Invoke(parameters);
            parameters
                .AddChildContent<LyraFactTileRow>(row => row
                    .Add(component => component.Term, "Repository")
                    .Add(component => component.Icon, Text("R"))
                    .Add(component => component.ChildContent, Text("lyra-europe-blazor")))
                .AddChildContent<LyraFactTileRow>(row => row
                    .Add(component => component.Term, "Branch")
                    .Add(component => component.ChildContent, Text("release/1.9.0")));
        });

    // ---- Structure ------------------------------------------------------------------------------

    [Fact]
    public void APlainTile_IsAGroupNamedByItsTitle_AndTheTitleIsCenteredByDefault()
    {
        var tile = RenderTile();

        var root = tile.Find(".lyra-fact-tile");
        Assert.Equal("DIV", root.TagName);
        Assert.Equal("group", root.GetAttribute("role"));
        var title = tile.Find(".lyra-fact-tile__title-text");
        Assert.Equal("Source", title.TextContent);
        Assert.Equal(title.Id, root.GetAttribute("aria-labelledby"));
        Assert.Equal(LyraAlignment.Center, tile.Instance.TitleAlign);
        Assert.Contains("lyra-fact-tile--title-center", root.ClassList);
        Assert.DoesNotContain("lyra-fact-tile--action", root.ClassList);
        Assert.False(root.HasAttribute("style"));
    }

    [Theory]
    [InlineData(LyraAlignment.Start, "lyra-fact-tile--title-start")]
    [InlineData(LyraAlignment.Center, "lyra-fact-tile--title-center")]
    [InlineData(LyraAlignment.End, "lyra-fact-tile--title-end")]
    [InlineData(LyraAlignment.Stretch, "lyra-fact-tile--title-start")]
    public void TheTitleAlignment_IsOneClassOfTheTile_AndStretchReadsAsStart(LyraAlignment align, string expected)
    {
        var tile = RenderTile(parameters => parameters.Add(component => component.TitleAlign, align));

        var classes = tile.Find(".lyra-fact-tile").ClassList.Where(name => name.StartsWith("lyra-fact-tile--title-", StringComparison.Ordinal)).ToArray();
        Assert.Equal([expected], classes);
    }

    [Fact]
    public void TheTitleIcon_IsDecorative_AndAbsentWhenNotGiven()
    {
        var without = RenderTile();
        var with = RenderTile(parameters => parameters.Add(component => component.Icon, Text("I")));

        Assert.Empty(without.FindAll(".lyra-fact-tile__title-icon"));
        var icon = with.Find(".lyra-fact-tile__title-icon");
        Assert.Equal("true", icon.GetAttribute("aria-hidden"));
        Assert.Equal("I", icon.TextContent);
    }

    [Fact]
    public void EveryRow_HasThreeCellsInOrder_IconLabelValue_EvenWithoutAnIcon()
    {
        var tile = RenderTile();

        var rows = tile.FindAll(".lyra-fact-tile__row");
        Assert.Equal(2, rows.Count);
        foreach (var row in rows)
        {
            Assert.Equal(
                ["lyra-fact-tile__icon", "lyra-fact-tile__label", "lyra-fact-tile__value"],
                row.Children.Select(cell => cell.ClassName!).ToArray());
            Assert.Equal("true", row.Children[0].GetAttribute("aria-hidden"));
        }

        Assert.Equal("R", rows[0].Children[0].TextContent);
        Assert.Equal("Repository", rows[0].Children[1].TextContent);
        Assert.Equal("lyra-europe-blazor", rows[0].Children[2].TextContent);
        // No icon given: the cell is there, empty, so the label keeps its column.
        Assert.Equal(string.Empty, rows[1].Children[0].TextContent);
        Assert.Equal("Branch", rows[1].Children[1].TextContent);
        Assert.Equal("release/1.9.0", rows[1].Children[2].TextContent);
    }

    [Fact]
    public void ARowWithAnHref_HasALinkValue_AndARowWithoutOneHasNone()
    {
        var tile = Render<LyraFactTile>(parameters => parameters
            .Add(component => component.Title, "Source")
            .AddChildContent<LyraFactTileRow>(row => row
                .Add(component => component.Term, "Repository")
                .Add(component => component.Href, "/depots/blazor")
                .Add(component => component.ChildContent, Text("lyra-europe-blazor")))
            .AddChildContent<LyraFactTileRow>(row => row
                .Add(component => component.Term, "Commit")
                .Add(component => component.ChildContent, Text("9f3c2a1"))));

        var rows = tile.FindAll(".lyra-fact-tile__row");
        var link = rows[0].QuerySelector(".lyra-fact-tile__value a.lyra-link")!;
        Assert.Equal("/depots/blazor", link.GetAttribute("href"));
        Assert.Equal("lyra-europe-blazor", link.TextContent);
        Assert.Empty(rows[1].QuerySelectorAll("a"));
    }

    [Theory]
    [InlineData("javascript:alert(1)")]
    [InlineData("//elsewhere.example/x")]
    public void ARowLink_RefusesAnUnsafeHref(string href)
    {
        Assert.Throws<InvalidOperationException>(() => Render<LyraFactTile>(parameters => parameters
            .Add(component => component.Title, "Source")
            .AddChildContent<LyraFactTileRow>(row => row
                .Add(component => component.Term, "Repository")
                .Add(component => component.Href, href)
                .Add(component => component.ChildContent, Text("x")))));
    }

    [Fact]
    public void AValue_KeepsItsWholeTextInThePage_ForTheTooltipAndForReaders()
    {
        const string Long = "release/1.9.0-a-branch-name-much-too-long-for-its-column-so-the-ellipsis-cuts-it";
        var tile = Render<LyraFactTile>(parameters => parameters
            .Add(component => component.Title, "Source")
            .AddChildContent<LyraFactTileRow>(row => row
                .Add(component => component.Term, "A label wider than its column")
                .Add(component => component.ChildContent, Text(Long))));

        // The cut is drawn by the stylesheet; the text is whole in the cell, which the tooltip script reads.
        Assert.Equal(Long, tile.Find(".lyra-fact-tile__value").TextContent.Trim());
        Assert.Equal("A label wider than its column", tile.Find(".lyra-fact-tile__label").TextContent);
    }

    [Fact]
    public void ABadgeInAValue_IsRenderedAsAnOrdinaryBadge_TheSmallSizeComingFromTheValueCell()
    {
        var tile = Render<LyraFactTile>(parameters => parameters
            .Add(component => component.Title, "Run")
            .AddChildContent<LyraFactTileRow>(row => row
                .Add(component => component.Term, "Status")
                .AddChildContent<LyraBadge>(badge => badge.Add(component => component.Tone, LyraTone.Success).AddChildContent("Réussi"))));

        var badge = tile.Find(".lyra-fact-tile__value > .lyra-badge");
        Assert.Equal("Réussi", badge.TextContent.Trim());
        Assert.False(badge.HasAttribute("style"));
    }

    // ---- The whole tile as a link or a button ---------------------------------------------------

    [Fact]
    public void ATileWithHref_IsOneLink_NamedByItsContent_DrawnLikeTheStatTile()
    {
        var tile = RenderTile(parameters => parameters.Add(component => component.Href, "/runs/1"));

        var root = tile.Find(".lyra-fact-tile");
        Assert.Equal("A", root.TagName);
        Assert.Equal("/runs/1", root.GetAttribute("href"));
        Assert.Contains("lyra-fact-tile--action", root.ClassList);
        Assert.Null(root.GetAttribute("role"));
        Assert.Null(root.GetAttribute("aria-label"));
        Assert.Empty(tile.FindAll("button"));
        Assert.Contains("Source", root.TextContent, StringComparison.Ordinal);
        Assert.Contains("Repository", root.TextContent, StringComparison.Ordinal);
        Assert.DoesNotContain("<div", root.InnerHtml, StringComparison.Ordinal);
    }

    [Fact]
    public void ATileWithOnClick_IsOneButton_AndClicksTheCallback()
    {
        var clicks = 0;
        var tile = RenderTile(parameters => parameters.Add(component => component.OnClick, () => clicks++));

        var root = tile.Find(".lyra-fact-tile");
        Assert.Equal("BUTTON", root.TagName);
        Assert.Equal("button", root.GetAttribute("type"));
        Assert.Contains("lyra-fact-tile--action", root.ClassList);
        Assert.Empty(tile.FindAll("a"));
        Assert.DoesNotContain("<div", root.InnerHtml, StringComparison.Ordinal);

        root.Click();
        Assert.Equal(1, clicks);
    }

    [Fact]
    public void ATile_WithHrefAndOnClick_Throws()
    {
        var exception = Assert.Throws<ArgumentException>(() => RenderTile(parameters => parameters
            .Add(component => component.Href, "/a")
            .Add(component => component.OnClick, () => { })));

        Assert.Equal("Href", exception.ParamName);
        Assert.Contains("LyraFactTile", exception.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("javascript:alert(1)")]
    [InlineData("//elsewhere.example/x")]
    public void ATile_RefusesAnUnsafeHref(string href)
    {
        Assert.Throws<InvalidOperationException>(() => RenderTile(parameters => parameters.Add(component => component.Href, href)));
    }

    [Fact]
    public void ALinkRow_InAClickableTile_Throws_BecauseALinkCannotSitInALinkOrAButton()
    {
        void RenderWith(Action<ComponentParameterCollectionBuilder<LyraFactTile>> configure) =>
            Render<LyraFactTile>(parameters =>
            {
                parameters.Add(component => component.Title, "Source");
                configure(parameters);
                parameters.AddChildContent<LyraFactTileRow>(row => row
                    .Add(component => component.Term, "Repository")
                    .Add(component => component.Href, "/depots")
                    .Add(component => component.ChildContent, Text("x")));
            });

        Assert.Throws<InvalidOperationException>(() => RenderWith(parameters => parameters.Add(component => component.Href, "/runs/1")));
        Assert.Throws<InvalidOperationException>(() => RenderWith(parameters => parameters.Add(component => component.OnClick, () => { })));
        // A plain tile takes it.
        RenderWith(_ => { });
    }

    // ---- The tile rule --------------------------------------------------------------------------

    [Fact]
    public void ADoubleWidthTile_CarriesTheDoubleClass_OnItsRoot_InEveryMode()
    {
        var plain = RenderTile(parameters => parameters.Add(component => component.DoubleWidth, true));
        var link = RenderTile(parameters => parameters.Add(component => component.DoubleWidth, true).Add(component => component.Href, "/a"));
        var button = RenderTile(parameters => parameters.Add(component => component.DoubleWidth, true).Add(component => component.OnClick, () => { }));
        var single = RenderTile();

        Assert.Contains("lyra-tile--double", plain.Find(".lyra-fact-tile").ClassList);
        Assert.Contains("lyra-tile--double", link.Find(".lyra-fact-tile").ClassList);
        Assert.Contains("lyra-tile--double", button.Find(".lyra-fact-tile").ClassList);
        Assert.DoesNotContain("lyra-tile--double", single.Find(".lyra-fact-tile").ClassList);
    }

    [Fact]
    public void ATileGrid_KeepsTheFactTilesAsItsDirectChildren_SoTheTileRuleReachesThem()
    {
        var grid = Render<LyraTileGrid>(parameters => parameters
            .AddChildContent<LyraFactTile>(tile => tile.Add(component => component.Title, "A"))
            .AddChildContent<LyraFactTile>(tile => tile.Add(component => component.Title, "B").Add(component => component.Href, "/b"))
            .AddChildContent<LyraFactTile>(tile => tile.Add(component => component.Title, "C").Add(component => component.OnClick, () => { })));

        var children = grid.Find(".lyra-tile-grid").Children;
        Assert.Equal(["DIV", "A", "BUTTON"], children.Select(child => child.TagName).ToArray());
        Assert.All(children, child => Assert.Contains("lyra-fact-tile", child.ClassList));
    }

    [Fact]
    public void TheTileGridRule_ReachesTheFactTile_AndItsRowsKeepOneThreeColumnGrid()
    {
        var reach = ShippedLookTests.Body(".lyra-tile-grid > :is(.lyra-card, .lyra-selectable-card, .lyra-stat-tile, .lyra-fact-tile, .lyra-nav-tile)");
        Assert.Equal("100%", ShippedLookTests.Value(reach, "block-size"));
        Assert.Equal("0", ShippedLookTests.Value(reach, "min-inline-size"));
        Assert.Equal("0", ShippedLookTests.Value(reach, "min-block-size"));

        // The columns: a fixed icon track, then the label as wide as its widest text but never more than half of
        // the rest (R1-4, then a consumer request of 2026-11-15), then the value on the room left, shared by the rows block and,
        // as a subgrid, by every row; a host may still fix the label track with --lyra-fact-tile-label-width.
        var rows = ShippedLookTests.Body(".lyra-fact-tile__rows");
        Assert.Equal("var(--lyra-fact-tile-columns)", ShippedLookTests.Value(rows, "grid-template-columns"));
        Assert.Contains("--lyra-fact-tile-columns: var(--lyra-fact-tile-icon-width, 1.25rem) var(--lyra-fact-tile-label-width, fit-content(calc((100% - var(--lyra-fact-tile-icon-width, 1.25rem) - 2 * var(--lyra-space-sm)) / 2))) minmax(0, 1fr)", rows, StringComparison.Ordinal);
        Assert.Equal("grid", ShippedLookTests.Value(rows, "display"));
        // The value is drawn a step under the body text, at the label size (R1-4), the label a step under it again.
        Assert.Equal("var(--lyra-font-size-label)", ShippedLookTests.Value(ShippedLookTests.Body(".lyra-fact-tile__value"), "font-size"));
        Assert.Equal("var(--lyra-font-size-sm)", ShippedLookTests.Value(ShippedLookTests.Body(".lyra-fact-tile__label"), "font-size"));
        Assert.Equal("auto", ShippedLookTests.Value(rows, "overflow-y"));
        var row = ShippedLookTests.Body(".lyra-fact-tile__row");
        Assert.Contains("grid-template-columns: subgrid", row, StringComparison.Ordinal);
        Assert.Equal("1 / -1", ShippedLookTests.Value(row, "grid-column"));
        // A row is as tall as the density makes a control, so compact and comfortable tiles differ in height.
        Assert.Equal("calc(var(--lyra-control-height) * 0.875)", ShippedLookTests.Value(row, "min-block-size"));
        // A clickable tile clips its rows: a scrolling region inside a link or a button is a nested focus stop.
        Assert.Equal("hidden", ShippedLookTests.Value(ShippedLookTests.Body(".lyra-fact-tile--action > .lyra-fact-tile__rows"), "overflow"));
    }

    [Fact]
    public void TheLabelAndTheValue_AreCutByAnEllipsis_OnOneLine()
    {
        foreach (var selector in new[] { ".lyra-fact-tile__label", ".lyra-fact-tile__value" })
        {
            var body = ShippedLookTests.Body(selector);
            Assert.Equal("hidden", ShippedLookTests.Value(body, "overflow"));
            Assert.Equal("ellipsis", ShippedLookTests.Value(body, "text-overflow"));
            Assert.Equal("nowrap", ShippedLookTests.Value(body, "white-space"));
            Assert.Equal("0", ShippedLookTests.Value(body, "min-inline-size"));
        }
    }

    [Fact]
    public void ABadgeInAValue_IsDrawnSmall_ByTheValueCell()
    {
        var body = ShippedLookTests.Body(".lyra-fact-tile__value .lyra-badge");
        Assert.Equal("calc(var(--lyra-control-height) * 0.75)", ShippedLookTests.Value(body, "--lyra-badge-height"));
        Assert.Equal("var(--lyra-font-size-xs)", ShippedLookTests.Value(body, "font-size"));
        Assert.Equal("100%", ShippedLookTests.Value(body, "max-inline-size"));
    }

    [Fact]
    public void AClickableFactTile_ShipsTheHoverAndTheFocusRingOfTheClickableTiles()
    {
        Assert.Contains("var(--lyra-focus-ring)", ShippedLookTests.Body(".lyra-fact-tile--action:focus-visible"), StringComparison.Ordinal);
        Assert.Contains("color-mix", ShippedLookTests.Body(".lyra-fact-tile--action:hover"), StringComparison.Ordinal);
        Assert.Equal("pointer", ShippedLookTests.Value(ShippedLookTests.Body(".lyra-fact-tile--action"), "cursor"));
        // The value clips what it holds, so a link in it takes its ring inside.
        Assert.Contains("var(--lyra-focus-ring-inset)", ShippedLookTests.Body(".lyra-fact-tile__value :focus-visible"), StringComparison.Ordinal);
    }

    // ---- The tooltip ----------------------------------------------------------------------------

    [Fact]
    public async Task ATile_TurnsThePackageTooltipsOnOnce_AndOffWhenDisposed()
    {
        var module = JSInterop.SetupModule(LyraModules.Tooltip);

        var tile = RenderTile();
        tile.WaitForAssertion(() => Assert.Single(module.Invocations["installPackageTooltips"]));
        tile.Render(parameters => parameters.Add(component => component.Title, "Source again"));
        Assert.Single(module.Invocations["installPackageTooltips"]);
        Assert.Empty(module.Invocations["uninstallPackageTooltips"]);

        await tile.Instance.DisposeAsync();
        Assert.Single(module.Invocations["uninstallPackageTooltips"]);
    }

    [Fact]
    public void TheTooltipScript_ReadsTheCutLabelAndValueOfAFactTile()
    {
        var script = File.ReadAllText(Path.Combine(ShippedLookTests.RepositoryRoot(), "src", "LyraEuropa.Blazor", "wwwroot", "lyra-tooltip.js"));

        var start = script.IndexOf("const CUT_CELL = ", StringComparison.Ordinal);
        Assert.True(start >= 0);
        var selectors = script[start..script.IndexOf(';', start)];
        Assert.Contains(".lyra-fact-tile__label", selectors, StringComparison.Ordinal);
        Assert.Contains(".lyra-fact-tile__value", selectors, StringComparison.Ordinal);
        // Every data cell of a grid, whatever rule cuts it (a host rule of white-space nowrap included).
        Assert.Contains(".lyra-data-grid tbody tr:not(.lyra-data-grid__spacer) > td", selectors, StringComparison.Ordinal);
        Assert.Contains(".lyra-data-grid__cell--text", selectors, StringComparison.Ordinal);
        Assert.Contains(".lyra-data-grid__title", selectors, StringComparison.Ordinal);
        Assert.Contains(".lyra-page-header__trail-text", selectors, StringComparison.Ordinal);
        Assert.Contains(".lyra-multi-select-compact__text", selectors, StringComparison.Ordinal);
    }
}

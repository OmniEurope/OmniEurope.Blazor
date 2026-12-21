using System.Text.RegularExpressions;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using LyraEuropa.Blazor.Components;

namespace LyraEuropa.Blazor.Tests;

/// <summary>
/// Non-regression of the second batch of the PLAN-004 mockup (lot 7): density (T21, T22), grids
/// (T15, T17 a and b), form states (T17 c, T18 c), settings tiles and the file field (T20, T21), the
/// notification mark and the shell (T18 b). Each test reads the source stylesheet, or renders the
/// component when the markup is what matters.
/// </summary>
public sealed class ShippedLookDensityTests : LyraBunitContext
{
    private const string ComfortableDensity = ":root,\n[data-lyra-density=\"comfortable\"]";
    private const string CompactDensity = "[data-lyra-density=\"compact\"]";
    private const string SpaciousDensity = "[data-lyra-density=\"spacious\"]";

    /// <summary>The tokens of the mockup's density blocks, every one of them sized per level.</summary>
    private static readonly string[] DensityTokens =
    [
        "--lyra-control-height", "--lyra-control-font", "--lyra-button-pad-x", "--lyra-input-pad-y",
        "--lyra-cell-pad-y", "--lyra-card-pad", "--lyra-alert-pad-y", "--lyra-alert-pad-x",
        "--lyra-item-pad-y", "--lyra-tile-pad-y", "--lyra-tile-height", "--lyra-form-gap", "--lyra-cal-cell", "--lyra-pop-pad",
        "--lyra-field-gap", "--lyra-check-size", "--lyra-switch-h", "--lyra-icon-box",
        "--lyra-badge-pad-y", "--lyra-badge-height", "--lyra-section-pad", "--lyra-alert-icon", "--lyra-alert-glyph"
    ];

    // ---- T21, T22: the density tokens ----

    [Fact]
    public void EveryDensityBlock_DeclaresTheSameSetOfTokens()
    {
        var comfortable = Declared(ShippedLookTests.Body(ComfortableDensity));
        var compact = Declared(ShippedLookTests.Body(CompactDensity));
        var spacious = Declared(ShippedLookTests.Body(SpaciousDensity));

        Assert.Equal(comfortable, compact);
        Assert.Equal(comfortable, spacious);
        Assert.Superset(DensityTokens.ToHashSet(StringComparer.Ordinal), comfortable);
    }

    [Theory]
    // The control heights: 28 px by default, one step down (24 px) and one up (34 px), at scale 1.
    [InlineData("--lyra-control-height", "calc(1.75rem * var(--lyra-control-scale, 1))", "calc(1.5rem * var(--lyra-control-scale, 1))", "calc(2.125rem * var(--lyra-control-scale, 1))")]
    [InlineData("--lyra-control-font", "calc(0.875rem * var(--lyra-control-scale, 1))", "calc(0.75rem * var(--lyra-control-scale, 1))", "calc(0.9375rem * var(--lyra-control-scale, 1))")]
    // The mockup's pixels written in rem (16 px each), so the host's text size scales them with the text.
    [InlineData("--lyra-cell-pad-y", "0.5rem", "0.125rem", "0.75rem")]
    [InlineData("--lyra-card-pad", "0.875rem", "0.5rem", "1.125rem")]
    [InlineData("--lyra-switch-h", "1.25rem", "1rem", "1.5rem")]
    [InlineData("--lyra-icon-box", "2.25rem", "1.625rem", "2.75rem")]
    // The height floor of a tile row of an LyraTileGrid with UniformSize: 10rem comfortable, the compact and
    // spacious levels scaled by 0.85 and 1.15, in rem so the text size follows.
    [InlineData("--lyra-tile-height", "10rem", "8.5rem", "11.5rem")]
    public void DensityLevels_TakeTheValuesOfTheMockup(string token, string comfortable, string compact, string spacious)
    {
        Assert.Equal(comfortable, ShippedLookTests.Value(ShippedLookTests.Body(ComfortableDensity), token));
        Assert.Equal(compact, ShippedLookTests.Value(ShippedLookTests.Body(CompactDensity), token));
        Assert.Equal(spacious, ShippedLookTests.Value(ShippedLookTests.Body(SpaciousDensity), token));
    }

    [Fact]
    public void PageAndCodeBlockHeaders_FollowTheControlHeight_WithoutAFixedFloor()
    {
        // A rem floor (2.25rem, 2rem) outgrew the lower control heights and kept both headers at the
        // same height in compact and spacious density, which the showcase density probe refuses.
        Assert.Equal("calc(var(--lyra-control-height) + 0.5rem)", ShippedLookTests.Value(ShippedLookTests.Body(".lyra-page-header"), "--lyra-page-header-line"));
        Assert.Equal("calc(var(--lyra-control-height) + 0.25rem)", ShippedLookTests.Value(ShippedLookTests.Body(".lyra-code-block__header"), "min-block-size"));
    }

    [Fact]
    public void OneLineFields_TakeTheControlHeight_BelowTheSizeRules()
    {
        // recette R-025: Chromium's inner date box, then a theme font's metrics, pushed a 28 px field to 29.5 px.
        var body = ShippedLookTests.Body("input.lyra-input");

        Assert.Equal("var(--lyra-control-height)", ShippedLookTests.Value(body, "block-size"));
        Assert.Equal("0", ShippedLookTests.Value(body, "padding-block"));
    }

    [Theory]
    [InlineData(".lyra-button", "font-size", "var(--lyra-control-font)")]
    [InlineData(".lyra-button", "padding-inline", "var(--lyra-button-pad-x)")]
    [InlineData(".lyra-input", "font-size", "var(--lyra-control-font)")]
    [InlineData(".lyra-input", "padding", "var(--lyra-input-pad-y)")]
    [InlineData(".lyra-input", "min-height", "var(--lyra-control-height)")]
    [InlineData(".lyra-text-area__input", "min-height", "var(--lyra-control-height)")]
    [InlineData(".lyra-data-grid__table :is(th, td)", "padding", "var(--lyra-cell-pad-y)")]
    [InlineData(".lyra-card__body", "padding", "var(--lyra-card-pad)")]
    [InlineData(".lyra-alert", "padding", "var(--lyra-alert-pad-y) var(--lyra-alert-pad-x)")]
    [InlineData(".lyra-menu__item", "padding", "var(--lyra-item-pad-y)")]
    [InlineData(".lyra-menu", "padding", "var(--lyra-pop-pad)")]
    [InlineData(".lyra-tabs__tab", "padding-block", "var(--lyra-item-pad-y)")]
    [InlineData(".lyra-settings-tile", "padding", "var(--lyra-tile-pad-y)")]
    [InlineData(".lyra-settings-tile__icon", "block-size", "var(--lyra-icon-box)")]
    [InlineData(".lyra-upload__file", "padding", "var(--lyra-item-pad-y)")]
    [InlineData(".lyra-upload__file-icon", "inline-size", "var(--lyra-icon-box)")]
    [InlineData(".lyra-upload__zone", "padding", "var(--lyra-section-pad)")]
    [InlineData(".lyra-badge", "padding", "var(--lyra-badge-pad-y)")]
    [InlineData(".lyra-badge", "min-height", "var(--lyra-badge-height)")]
    [InlineData(".lyra-badge", "min-width", "var(--lyra-badge-height)")]
    [InlineData(".lyra-notification", "padding", "var(--lyra-alert-pad-y)")]
    [InlineData(".lyra-dialog__content", "padding", "var(--lyra-card-pad)")]
    [InlineData(".lyra-form-field", "gap", "var(--lyra-field-gap)")]
    [InlineData(".lyra-disc", "block-size", "var(--lyra-icon-box)")]
    [InlineData(".lyra-switch__track", "block-size", "var(--lyra-switch-h)")]
    [InlineData(".lyra-switch__track", "inline-size", "calc(var(--lyra-switch-h) * 1.8)")]
    [InlineData(".lyra-switch__thumb", "block-size", "calc(var(--lyra-switch-h) - 6px)")]
    [InlineData(".lyra-switch--checked .lyra-switch__thumb", "transform", "translateX(calc(var(--lyra-switch-h) * 0.8))")]
    [InlineData(".lyra-radio::before", "block-size", "0.5rem")]
    [InlineData(".lyra-header", "padding", "var(--lyra-item-pad-y)")]
    [InlineData(".lyra-settings-section > .lyra-card__body", "padding", "var(--lyra-section-pad)")]
    [InlineData(".lyra-calendar", "padding", "var(--lyra-pop-pad)")]
    [InlineData(".lyra-calendar", "--lyra-button-size", "var(--lyra-control-height)")]
    [InlineData(".lyra-calendar", "background", "var(--lyra-overlay-background")]
    [InlineData(".lyra-calendar", "box-shadow", "var(--lyra-overlay-shadow")]
    [InlineData(".lyra-calendar__grid", "grid-template-columns", "var(--lyra-cal-cell)")]
    [InlineData(".lyra-calendar__day", "block-size", "var(--lyra-cal-cell)")]
    [InlineData(".lyra-calendar__day", "inline-size", "var(--lyra-cal-cell)")]
    [InlineData(".lyra-calendar__day", "font-size", "var(--lyra-control-font)")]
    [InlineData(".lyra-calendar__weekday", "padding-block", "var(--lyra-item-pad-y)")]
    [InlineData(".lyra-calendar__title", "font-size", "var(--lyra-control-font)")]
    [InlineData(".lyra-date__toggle", "block-size", "var(--lyra-control-height)")]
    [InlineData(".lyra-date__field .lyra-input", "padding-inline-end", "var(--lyra-control-height)")]
    [InlineData(".lyra-time__col", "inline-size", "var(--lyra-cal-cell)")]
    [InlineData(".lyra-time__list", "max-block-size", "var(--lyra-cal-cell)")]
    [InlineData(".lyra-time__item", "padding", "var(--lyra-item-pad-y)")]
    // The scheduler's time grid is a table: its cells, the appointments they hold and an
    // appointment's move and place buttons read the table cell token, so a slot holding an
    // appointment grows with the density like an empty one (the comfortable values are unchanged).
    [InlineData(".lyra-scheduler-grid__table th,\n.lyra-scheduler-grid__table td", "padding", "calc(var(--lyra-cell-pad-y) / 2)")]
    [InlineData(".lyra-scheduler-grid .lyra-scheduler__appointment,\n.lyra-week-view .lyra-scheduler__appointment,\n.lyra-month-view .lyra-scheduler__appointment", "padding", "calc(var(--lyra-cell-pad-y) / 4)")]
    [InlineData(".lyra-scheduler__move", "padding", "calc(var(--lyra-cell-pad-y) / 4)")]
    [InlineData(".lyra-scheduler__place", "padding", "calc(var(--lyra-cell-pad-y) / 4)")]
    // Paddings written as a shorthand holding var(), which the density probe did not read before:
    // the same table cell token, halved or quartered so the comfortable values are unchanged.
    [InlineData(".lyra-rich-text :is(td, th)", "padding", "calc(var(--lyra-cell-pad-y) / 2)")]
    [InlineData(".lyra-diff-viewer__pane-title", "padding", "calc(var(--lyra-cell-pad-y) / 2)")]
    [InlineData(".lyra-code-viewer__code", "padding-block", "calc(var(--lyra-cell-pad-y) / 2)")]
    [InlineData(".lyra-unified-diff__hunk td", "padding", "calc(var(--lyra-cell-pad-y) / 4)")]
    public void SizedComponents_ReadTheirSizeFromTheDensity(string selector, string property, string expected)
    {
        var rule = ShippedLookTests.Rules().Where(rule => rule.Selector == selector)
            .Select(rule => rule.Body)
            .FirstOrDefault(body => Regex.IsMatch(body, @"(?:^|;|\{)\s*" + Regex.Escape(property) + @"\s*:"));
        Assert.True(rule is not null, $"No {property} on {selector}.");
        Assert.Contains(expected, ShippedLookTests.Value(rule, property), StringComparison.Ordinal);
    }

    /// <summary>
    /// recette R-345: in a data row, an icon-only button (the host's or the grid's own edit
    /// actions) is a square of the badge height, the token the status badges of the same row read.
    /// </summary>
    [Fact]
    public void GridRowIconButtons_AreSquaresOfTheBadgeHeight()
    {
        var rule = ShippedLookTests.Body(
            ".lyra-data-grid__row > td :is(.lyra-button--icon, .lyra-data-grid__icon-button)");

        foreach (var property in new[] { "--lyra-button-size", "block-size", "inline-size", "min-inline-size" })
        {
            Assert.Equal("var(--lyra-badge-height)", ShippedLookTests.Value(rule, property));
        }

        Assert.Equal("0", ShippedLookTests.Value(rule, "padding"));
    }

    [Fact]
    public void CheckBoxes_AndRadios_TakeTheDensityCheckSize()
    {
        var shared = ShippedLookTests.Rules().Single(rule => rule.Selector.Contains(".lyra-radio", StringComparison.Ordinal)
            && rule.Selector.Contains(".lyra-checkbox", StringComparison.Ordinal)
            && rule.Body.Contains("appearance: none", StringComparison.Ordinal)).Body;
        Assert.Equal("var(--lyra-check-size)", ShippedLookTests.Value(shared, "block-size"));
        Assert.Equal("var(--lyra-check-size)", ShippedLookTests.Value(shared, "inline-size"));
        Assert.Equal("var(--lyra-check-size)", ShippedLookTests.Value(ShippedLookTests.Body(".lyra-checkbox-nullable__indicator"), "height"));
    }

    [Fact]
    public void DensityRules_RaiseNoSpecificity_TheOnlySelectorsNamingTheAttributeAreTheThreeBlocks()
    {
        var naming = ShippedLookTests.Rules()
            .Where(rule => rule.Selector.Contains("data-lyra-density", StringComparison.Ordinal))
            .Select(rule => rule.Selector)
            .ToList();

        Assert.Equal([ComfortableDensity, CompactDensity, SpaciousDensity], naming);
    }

    // ---- T21: a Density parameter on the components that carry one ----

    [Theory]
    [InlineData("LyraCard")]
    [InlineData("LyraAlert")]
    [InlineData("LyraPanelMenu")]
    [InlineData("LyraProfileMenu")]
    [InlineData("LyraContextMenu")]
    [InlineData("LyraTabs")]
    [InlineData("LyraSettingsTile")]
    public void Density_IsRenderedOnTheRootOnlyWhenSet(string component)
    {
        var inherited = RenderWithDensity(component, null);
        Assert.False(inherited.HasAttribute("data-lyra-density"), $"{component} renders a density it was not given.");

        foreach (var density in Enum.GetValues<LyraDensity>())
        {
            var own = RenderWithDensity(component, density);
            Assert.Equal(density.ToString().ToLowerInvariant(), own.GetAttribute("data-lyra-density"));
        }
    }

    [Fact]
    public void ContextMenu_CarriesItsDensityOnThePopupToo_WhichThePortalMovesOutOfTheTrigger()
    {
        var menu = Render<LyraContextMenu>(parameters => parameters
            .Add(component => component.Open, true)
            .Add(component => component.Density, LyraDensity.Spacious)
            .Add(component => component.TriggerContent, (RenderFragment)(builder => builder.AddContent(0, "Cible"))));

        Assert.Equal("spacious", menu.Find(".lyra-context-menu__popup").GetAttribute("data-lyra-density"));
        Assert.Contains("lyra-menu", menu.Find(".lyra-context-menu__popup").ClassList);
    }

    private AngleSharp.Dom.IElement RenderWithDensity(string component, LyraDensity? density)
    {
        RenderFragment content = builder => builder.AddContent(0, "Contenu");
        return component switch
        {
            "LyraCard" => Render<LyraCard>(p => p.Add(c => c.Density, density).Add(c => c.ChildContent, content)).Find(".lyra-card"),
            "LyraAlert" => Render<LyraAlert>(p => p.Add(c => c.Density, density).Add(c => c.ChildContent, content)).Find(".lyra-alert"),
            "LyraPanelMenu" => Render<LyraPanelMenu>(p => p.Add(c => c.Density, density)).Find(".lyra-panel-menu"),
            "LyraProfileMenu" => Render<LyraProfileMenu>(p => p.Add(c => c.Density, density).Add(c => c.SummaryContent, content)).Find(".lyra-profile-menu"),
            "LyraContextMenu" => Render<LyraContextMenu>(p => p.Add(c => c.Density, density).Add(c => c.TriggerContent, content)).Find(".lyra-context-menu"),
            "LyraTabs" => Render<LyraTabs>(p => p.Add(c => c.Density, density)).Find(".lyra-tabs"),
            "LyraSettingsTile" => Render<LyraSettingsTile>(p => p.Add(c => c.Density, density).Add(c => c.Title, "Réglage")).Find(".lyra-settings-tile"),
            _ => throw new ArgumentOutOfRangeException(nameof(component), component, null)
        };
    }

    // ---- T15, T17 a and b: grids ----

    [Fact]
    public void GridFrame_IsTheScrollingViewport_DressedLikeACard_WithAThinScrollbarTintedFromTheText()
    {
        var viewport = ShippedLookTests.Body(".lyra-data-grid__viewport");
        Assert.Equal("var(--lyra-grid-frame)", ShippedLookTests.Value(viewport, "background"));
        Assert.Equal("var(--lyra-card-radius, var(--lyra-radius))", ShippedLookTests.Value(viewport, "border-radius"));
        Assert.Equal("var(--lyra-card-shadow, 0 0 #0000)", ShippedLookTests.Value(viewport, "box-shadow"));
        Assert.Equal("auto", ShippedLookTests.Value(viewport, "overflow"));
        Assert.Equal("thin", ShippedLookTests.Value(viewport, "scrollbar-width"));
        Assert.Equal("color-mix(in srgb, var(--lyra-color-text) 28%, transparent) transparent", ShippedLookTests.Value(viewport, "scrollbar-color"));
        Assert.Contains("--lyra-grid-frame: var(--lyra-grid-background, var(--lyra-card-background, var(--lyra-color-surface)))", ShippedLookTests.Rules().First(rule => rule.Selector == ".lyra-data-grid").Body, StringComparison.Ordinal);
    }

    [Fact]
    public void GridTable_UsesTheSeparateBorderModel_AndLeavesItsCellsTableCells()
    {
        var table = ShippedLookTests.Body(".lyra-data-grid__table");
        Assert.Equal("separate", ShippedLookTests.Value(table, "border-collapse"));
        Assert.Equal("0", ShippedLookTests.Value(table, "border-spacing"));

        // Only the opt-in responsive layout, under its media query, turns cells into anything else.
        var display = ShippedLookTests.Rules()
            .Where(rule => Regex.IsMatch(rule.Selector, @"\btd\b") && Regex.IsMatch(rule.Body, @"(?:^|;)\s*display\s*:"))
            .Select(rule => rule.Selector)
            .ToList();
        Assert.All(display, selector => Assert.Contains("lyra-data-grid--responsive", selector, StringComparison.Ordinal));
    }

    [Fact]
    public void GridHeader_IsThinStickyAndMuted_WithARuleAndATintOfItsOwn()
    {
        Assert.Equal("sticky", ShippedLookTests.Value(ShippedLookTests.Body(".lyra-data-grid__table thead"), "position"));
        var head = ShippedLookTests.Body(".lyra-data-grid thead > tr > *");
        Assert.Equal("var(--lyra-header-fill)", ShippedLookTests.Value(head, "background"));
        Assert.Equal("var(--lyra-color-text-muted)", ShippedLookTests.Value(head, "color"));
        Assert.Equal("var(--lyra-border-width) solid var(--lyra-color-border)", ShippedLookTests.Value(head, "border-block-end"));
        Assert.Equal("600", ShippedLookTests.Value(ShippedLookTests.Body(".lyra-data-grid__table th"), "font-weight"));
        Assert.Contains("--lyra-header-fill: color-mix(in srgb, var(--lyra-color-text) 6%, var(--lyra-grid-frame))", ShippedLookTests.Rules().Single(rule => rule.Selector == ".lyra-data-grid" && rule.Body.Contains("--lyra-header-fill:", StringComparison.Ordinal)).Body, StringComparison.Ordinal);
        // The shadow gradient drawn under the header by a pseudo-element is gone: the rule replaces it.
        Assert.DoesNotContain(ShippedLookTests.Rules(), rule => rule.Selector.Contains("thead > tr:last-child", StringComparison.Ordinal) && rule.Selector.Contains("::after", StringComparison.Ordinal));
    }

    [Fact]
    public void GridRows_AreSeparatedStripedOrNot_AndTheSelectedRowIsTintedAndBoldWithoutASideBar()
    {
        var separators = ShippedLookTests.Rules().Single(rule => rule.Selector.Contains(":not(.lyra-data-grid--lines-none)", StringComparison.Ordinal));
        Assert.StartsWith(":where(", separators.Selector, StringComparison.Ordinal);
        Assert.Contains("color-mix(in srgb, var(--lyra-color-border) 55%, transparent)", separators.Body, StringComparison.Ordinal);

        Assert.Equal("color-mix(in srgb, var(--lyra-color-accent) 14%, transparent)", ShippedLookTests.Value(ShippedLookTests.Body(".lyra-data-grid tbody > .lyra-data-grid__row--selected"), "--lyra-row-fill"));
        Assert.Equal("600", ShippedLookTests.Value(ShippedLookTests.Body(".lyra-data-grid tbody > .lyra-data-grid__row--selected > td"), "font-weight"));
        var selectedRules = ShippedLookTests.Rules().Where(rule => rule.Selector.Contains("row--selected", StringComparison.Ordinal)).Select(rule => rule.Body).ToList();
        Assert.All(selectedRules, body => Assert.DoesNotMatch(@"box-shadow|border-inline|border-left|border-right", body));
    }

    [Fact]
    public void ActiveColumn_IsTintedAtSixPercent_LighterThanTheSelectedRow()
    {
        Assert.Contains("--lyra-column-active-fill: color-mix(in srgb, var(--lyra-color-accent) 6%, transparent)", ShippedLookTests.Rules().First(rule => rule.Selector == ".lyra-data-grid").Body, StringComparison.Ordinal);
    }

    [Fact]
    public void CompactStatus_IsAUtilityDotInTheFillColourBeforeThePageText()
    {
        Assert.Equal("inline-flex", ShippedLookTests.Value(ShippedLookTests.Body(".lyra-status"), "display"));
        var dot = ShippedLookTests.Body(".lyra-status::before");
        Assert.Equal("var(--lyra-status-dot, var(--lyra-color-text-muted))", ShippedLookTests.Value(dot, "background"));
        Assert.Equal("0.5rem", ShippedLookTests.Value(dot, "block-size"));
        foreach (var intention in new[] { "success", "info", "warning", "danger" })
        {
            Assert.Equal($"var(--lyra-color-{intention}-fill)", ShippedLookTests.Value(ShippedLookTests.Body($".lyra-status--{intention}"), "--lyra-status-dot"));
        }
    }

    [Fact]
    public void NumericColumns_AlignAtTheEnd_UnlessTheirAlignmentWasSet()
    {
        var grid = Render<NumericColumnsTestHost>();

        string[] Classes(string key) => grid.FindAll($"tbody td[data-lyra-col='{key}']").Select(cell => cell.ClassName ?? string.Empty).ToArray();
        var header = grid.FindAll("thead th").Single(cell => cell.TextContent.Contains("Durée", StringComparison.Ordinal));

        // The header of an end-aligned figure column stays at the start, like every title of the grid (client
        // rule: everything at the start); only its cells take the end and the figures of one width.
        Assert.Contains("lyra-data-grid__column--align-start", header.ClassList);
        Assert.DoesNotContain("lyra-data-grid__column--align-end", header.ClassList);
        Assert.DoesNotContain("lyra-data-grid__cell--numeric", header.ClassList);
        Assert.All(new[] { "name", "duration", "cost", "stretched-number", "stretched-text", "lambda", "templated", "header-end", "header-center" }, key => Assert.Equal(2, Classes(key).Length));
        // HeaderAlign places a header on purpose, whatever its cells do.
        var placedEnd = grid.FindAll("thead th").Single(cell => cell.TextContent.Contains("Total", StringComparison.Ordinal));
        Assert.Contains("lyra-data-grid__column--align-end", placedEnd.ClassList);
        Assert.All(Classes("header-end"), value => Assert.Contains("lyra-data-grid__cell--numeric", value, StringComparison.Ordinal));
        var placedCentre = grid.FindAll("thead th").Single(cell => cell.TextContent.Contains("Code", StringComparison.Ordinal));
        Assert.Contains("lyra-data-grid__column--align-center", placedCentre.ClassList);
        Assert.All(Classes("header-center"), value => Assert.Contains("lyra-data-grid__column--align-end", value, StringComparison.Ordinal));
        var centred = grid.FindAll("thead th").Single(cell => cell.TextContent.Contains("Coût", StringComparison.Ordinal));
        Assert.Contains("lyra-data-grid__column--align-start", centred.ClassList);
        Assert.All(Classes("duration"), value => Assert.Contains("lyra-data-grid__cell--numeric", value, StringComparison.Ordinal));
        Assert.All(Classes("name"), value => Assert.DoesNotContain("lyra-data-grid__cell--numeric", value, StringComparison.Ordinal));
        Assert.All(Classes("cost"), value =>
        {
            Assert.Contains("lyra-data-grid__column--align-center", value, StringComparison.Ordinal);
            Assert.DoesNotContain("lyra-data-grid__cell--numeric", value, StringComparison.Ordinal);
        });
        Assert.All(Classes("lambda"), value => Assert.DoesNotContain("lyra-data-grid__cell--numeric", value, StringComparison.Ordinal));
        // Stretch has no meaning for a column of text: it reads as the start, so a number still ends the line.
        Assert.All(Classes("stretched-number"), value => Assert.Contains("lyra-data-grid__cell--numeric", value, StringComparison.Ordinal));
        Assert.All(Classes("stretched-text"), value =>
        {
            Assert.Contains("lyra-data-grid__column--align-start", value, StringComparison.Ordinal);
            Assert.DoesNotContain("align-stretch", value, StringComparison.Ordinal);
        });
        // A template lays the cell out itself (here a link from the start): header and cells keep the
        // start instead of splitting the header to the end over start-aligned content.
        var templatedHeader = grid.FindAll("thead th").Single(cell => cell.TextContent.Contains("Numéro", StringComparison.Ordinal));
        Assert.DoesNotContain("lyra-data-grid__cell--numeric", templatedHeader.ClassList);
        Assert.All(Classes("templated"), value => Assert.Contains("lyra-data-grid__column--align-start", value, StringComparison.Ordinal));
        Assert.Equal("end", ShippedLookTests.Value(ShippedLookTests.Body(".lyra-data-grid .lyra-data-grid__cell--numeric"), "text-align"));
        Assert.Equal("tabular-nums", ShippedLookTests.Value(ShippedLookTests.Body(".lyra-data-grid .lyra-data-grid__cell--numeric"), "font-variant-numeric"));

        var selected = grid.FindAll("tbody tr").Single(row => row.ClassList.Contains("lyra-data-grid__row--selected"));
        Assert.Equal("true", selected.GetAttribute("aria-selected"));
    }

    [Fact]
    public void SystemScope_IsLightWhenTheSystemIs_AndDarkWhenItIsDark()
    {
        var css = ShippedLookTests.Uncommented(StylesheetSource.Read());
        Assert.Matches(@"@media \(prefers-color-scheme: light\) \{\s*\[data-lyra-theme=""system""\] \{ color-scheme: light; \}", css);
        Assert.Matches(@"@media \(prefers-color-scheme: dark\) \{\s*\[data-lyra-theme=""system""\] \{[^}]*color-scheme: dark;", css);

        // A preset scope following the system keeps the attribute these rules read.
        JSInterop.SetupModule(LyraModules.Theme);
        var scope = Render<LyraThemeScope>(parameters => parameters
            .Add(component => component.Appearance, LyraAppearance.System)
            .Add(component => component.Preset, LyraThemePresets.All[0])
            .AddChildContent("Contenu"));
        Assert.Equal("system", scope.Find(".lyra-theme-scope").GetAttribute("data-lyra-theme"));
    }

    // ---- T17 c, T18 c: form states ----

    [Fact]
    public void Fieldsets_TakeTheWidthOfTheirContainer_AndTheLegendItsWholeLine()
    {
        foreach (var selector in new[] { ".lyra-fieldset", ".lyra-choice-list" })
        {
            var body = ShippedLookTests.Body(selector);
            Assert.Equal("100%", ShippedLookTests.Value(body, "inline-size"));
            Assert.Equal("0", ShippedLookTests.Value(body, "min-inline-size"));
        }

        Assert.Equal("100%", ShippedLookTests.Value(ShippedLookTests.Body(".lyra-choice-list__legend"), "inline-size"));
    }

    [Fact]
    public void RadioDot_IsEightPixels_AndNoCheckBoxRuleCanReachTheSwitch()
    {
        Assert.Equal("0.5rem", ShippedLookTests.Value(ShippedLookTests.Body(".lyra-radio::before"), "inline-size"));
        Assert.DoesNotContain(ShippedLookTests.Rules(), rule => rule.Selector.Contains("lyra-checkbox", StringComparison.Ordinal) && rule.Selector.Contains("lyra-switch", StringComparison.Ordinal));

        // The switch is a button with the switch role: no check box input a check box rule could match.
        var value = false;
        var toggle = Render<LyraSwitch<bool>>(parameters => parameters
            .Add(component => component.Value, value)
            .Add(component => component.ValueExpression, () => value));
        Assert.Equal("BUTTON", toggle.Find(".lyra-switch").TagName);
        Assert.Equal("switch", toggle.Find(".lyra-switch").GetAttribute("role"));
        Assert.Empty(toggle.FindAll("input"));
    }

    [Fact]
    public void DisabledAndReadOnlyFields_LookDistinct()
    {
        var disabled = ShippedLookTests.Body(".lyra-input:disabled");
        var readOnly = ShippedLookTests.Body(".lyra-input[readonly]");
        Assert.Equal("var(--lyra-color-surface-muted)", ShippedLookTests.Value(disabled, "background"));
        Assert.Equal("var(--lyra-color-text-muted)", ShippedLookTests.Value(disabled, "color"));
        Assert.Equal("not-allowed", ShippedLookTests.Value(disabled, "cursor"));
        Assert.Equal("transparent", ShippedLookTests.Value(readOnly, "background"));
        Assert.Equal("dashed", ShippedLookTests.Value(readOnly, "border-style"));
        Assert.DoesNotContain("opacity", disabled, StringComparison.Ordinal);
        Assert.Contains(":not([readonly])", ShippedLookTests.Rules().Single(rule => rule.Selector.StartsWith(".lyra-input:hover", StringComparison.Ordinal)).Selector, StringComparison.Ordinal);
        Assert.Equal("var(--lyra-color-danger)", ShippedLookTests.Value(ShippedLookTests.Body(".lyra-input[aria-invalid=\"true\"]"), "border-color"));
    }

    [Fact]
    public void FieldError_LeadsWithADecorativeGlyph()
    {
        var field = Render<LyraFormField>(parameters => parameters
            .Add(component => component.Id, "name")
            .Add(component => component.Label, "Nom")
            .Add(component => component.Error, "Obligatoire"));

        var error = field.Find(".lyra-form-field__error");
        Assert.Equal("true", error.QuerySelector("svg.lyra-form-field__error-icon")!.GetAttribute("aria-hidden"));
        Assert.Equal("Obligatoire", error.TextContent.Trim());
    }

    // ---- T20: settings tiles ----

    [Fact]
    public void SettingsTile_StandsOutOnSixHundredthsOfTheTextInTheCardFill()
    {
        Assert.Equal(
            "color-mix(in srgb, var(--lyra-color-text) 6%, var(--lyra-card-background, var(--lyra-color-surface)))",
            ShippedLookTests.Value(ShippedLookTests.Body(".lyra-settings-tile"), "background"));
        Assert.Equal("var(--lyra-border-width) solid var(--lyra-card-border-color, var(--lyra-color-border))", ShippedLookTests.Value(ShippedLookTests.Body(".lyra-settings-tile"), "border"));
    }

    // ---- T20, T21: the file field and the reduced list ----

    [Fact]
    public void UploadField_WeldsAReadOnlyFieldToABrowseButton_UnderOneNativeControl()
    {
        IReadOnlyList<LyraUploadFile> files = [];
        var upload = Render<LyraUpload>(parameters => parameters
            .Add(component => component.Display, LyraUploadDisplay.Field)
            .Add(component => component.Id, "manifest")
            .Add(component => component.Files, files)
            .Add(component => component.FilesChanged, next => files = next));

        Assert.Empty(upload.FindAll(".lyra-upload__zone"));
        var field = upload.Find(".lyra-upload__field");
        Assert.Equal("Aucun fichier choisi", field.QuerySelector(".lyra-upload__field-value")!.TextContent);
        Assert.Contains("Parcourir", field.QuerySelector(".lyra-upload__field-button")!.TextContent, StringComparison.Ordinal);
        // The native control sits in the field and covers it: a click or Enter on it opens the picker.
        var input = field.QuerySelector("input[type=file]")!;
        Assert.Equal("manifest", input.Id);
        Assert.Contains("lyra-upload__input", input.ClassList);
        Assert.Contains("manifest-value", input.GetAttribute("aria-describedby"), StringComparison.Ordinal);

        upload.FindComponent<InputFile>().UploadFiles(InputFileContent.CreateFromText("hello", "deploy.yml", contentType: "text/yaml"));
        upload.Render(parameters => parameters.Add(component => component.Files, files));

        Assert.Equal("deploy.yml (5 o)", upload.Find(".lyra-upload__field-value").TextContent);
        Assert.Empty(upload.FindAll(".lyra-upload__list"));

        Assert.Equal("0", ShippedLookTests.Value(ShippedLookTests.Body(".lyra-upload__field-value"), "border-end-end-radius"));
        Assert.Equal("0", ShippedLookTests.Value(ShippedLookTests.Body(".lyra-upload__field-button"), "border-start-start-radius"));
        Assert.DoesNotMatch(@"(?:^|;)\s*gap\s*:", ShippedLookTests.Body(".lyra-upload__field"));
    }

    [Fact]
    public void UploadField_ReadsAsOneControl_WithABlueBrowseButton()
    {
        // recette R-013 and R-015: the field ran into a grey button and looked out of line.
        var upload = Render<LyraUpload>(parameters => parameters.Add(component => component.Display, LyraUploadDisplay.Field));

        Assert.Contains("lyra-button--primary", upload.Find(".lyra-upload__field-button").ClassList);
        var field = ShippedLookTests.Body(".lyra-upload__field-value");
        Assert.Equal("0", ShippedLookTests.Value(field, "border-inline-end-width"));
        // 40 %, not 60 %: the button keeps its whole text (170 px in German under tracked capitals) and the field yields, where 60 % left the row wider than a phone.
        Assert.Equal("min(12rem, 40%)", ShippedLookTests.Value(field, "min-inline-size"));
        Assert.StartsWith("calc(", ShippedLookTests.Value(field, "padding-inline-end"), StringComparison.Ordinal);
        Assert.Equal("0", ShippedLookTests.Value(field, "padding-block"));
    }

    [Fact]
    public void Sidebar_OpenWidth_Is12Point5Rem()
        // recette R-001: the open menu took 18rem, too wide; 30 % less.
        => Assert.Equal("12.5rem", ShippedLookTests.Value(ShippedLookTests.Body(".lyra-sidebar"), "--lyra-sidebar-width"));

    [Fact]
    public void FixedRowGrid_KeepsAnEditedRowAtTheRowHeight()
    {
        // recette R-017: editing a row of a fixed-height grid made it 13px taller.
        Assert.Equal("0", ShippedLookTests.Value(ShippedLookTests.Body(".lyra-data-grid--fixed-row-height tbody tr.lyra-data-grid__row--editing td"), "padding-block"));
        var controls = ShippedLookTests.Body(".lyra-data-grid--fixed-row-height tbody tr.lyra-data-grid__row--editing td :is(.lyra-input, .lyra-button)");
        Assert.Equal("calc(var(--lyra-row-height) - 0.25rem)", ShippedLookTests.Value(controls, "max-block-size"));
        Assert.Equal("0", ShippedLookTests.Value(controls, "min-block-size"));
    }

    [Fact]
    public void FixedRowGrid_CapsEveryBoxInACellBelowTheRow()
    {
        // Client application request (2026-11-20): a small LyraButton (26px) in a read cell grew a 44px row to
        // 50px (52px under Papier), the block padding leaving the line alone to the content. The cell centres its
        // line without padding (ClientReviewGridChartTests), and any box in it is capped below the row.
        Assert.Equal("calc(var(--lyra-row-height) - 0.25rem)",
            ShippedLookTests.Value(ShippedLookTests.Body(".lyra-data-grid--fixed-row-height tbody tr:not(.lyra-data-grid__spacer) td > *"), "max-block-size"));
    }

    [Fact]
    public void UploadField_KeepsTheZone_ForASelectionOfSeveralFiles()
    {
        var upload = Render<LyraUpload>(parameters => parameters
            .Add(component => component.Display, LyraUploadDisplay.Field)
            .Add(component => component.Multiple, true));

        Assert.NotNull(upload.Find(".lyra-upload__zone"));
        Assert.Empty(upload.FindAll(".lyra-upload__field"));
    }

    [Fact]
    public void ReducedList_ShowsTheThreeMostRecent_WithTheCountShowAllAndRemoveAll()
    {
        IReadOnlyList<LyraUploadFile> files = Enumerable.Range(1, 5).Select(index => new LyraUploadFile($"f{index}.pdf", 1024)).ToList();
        var removed = new List<string>();
        var upload = RenderMultipleUpload(files, next => files = next, parameters => parameters
            .Add(component => component.ReducedList, true)
            .Add(component => component.OnFileRemove, file => removed.Add(file.Name)));

        Assert.Equal(["f3.pdf", "f4.pdf", "f5.pdf"], upload.FindAll(".lyra-upload__file-name").Select(name => name.TextContent));
        Assert.Equal("5 fichiers", upload.Find(".lyra-upload__count").TextContent);
        var showAll = upload.Find(".lyra-upload__show-all");
        Assert.Equal("false", showAll.GetAttribute("aria-expanded"));
        Assert.Equal(upload.Find(".lyra-upload__list").Id, showAll.GetAttribute("aria-controls"));
        Assert.Contains("Afficher tout (5)", showAll.TextContent, StringComparison.Ordinal);

        showAll.Click();
        Assert.Equal(5, upload.FindAll(".lyra-upload__file").Count);
        Assert.Equal("true", upload.Find(".lyra-upload__show-all").GetAttribute("aria-expanded"));
        Assert.Contains("Réduire", upload.Find(".lyra-upload__show-all").TextContent, StringComparison.Ordinal);

        upload.Find(".lyra-upload__clear").Click();
        Assert.Equal(["f1.pdf", "f2.pdf", "f3.pdf", "f4.pdf", "f5.pdf"], removed);
        Assert.Empty(files);

        Assert.Equal("auto", ShippedLookTests.Value(ShippedLookTests.Body(".lyra-upload__clear"), "margin-inline-start"));
        Assert.Equal("rotate(180deg)", ShippedLookTests.Value(ShippedLookTests.Body(".lyra-upload__show-all[aria-expanded=\"true\"] .lyra-upload__chevron"), "transform"));
    }

    [Fact]
    public void ReducedList_HidesShowAll_AtThreeFilesOrFewer_AndDisablesRemoveAll_WhenEmpty()
    {
        IReadOnlyList<LyraUploadFile> files = [new("a.pdf", 10), new("b.pdf", 10), new("c.pdf", 10)];
        var upload = RenderMultipleUpload(files, next => files = next, parameters => parameters.Add(component => component.ReducedList, true));

        Assert.Equal(3, upload.FindAll(".lyra-upload__file").Count);
        Assert.Empty(upload.FindAll(".lyra-upload__show-all"));
        Assert.Equal("3 fichiers", upload.Find(".lyra-upload__count").TextContent);

        upload.Render(parameters => parameters.Add(component => component.Files, (IReadOnlyList<LyraUploadFile>)[]));
        Assert.Equal("Aucun fichier", upload.Find(".lyra-upload__count").TextContent);
        Assert.True(upload.Find(".lyra-upload__clear").HasAttribute("disabled"));

        var plain = RenderMultipleUpload(files, next => files = next);
        Assert.Empty(plain.FindAll(".lyra-upload__toolbar"));
    }

    [Fact]
    public void UploadProgress_IsTheProgressTheUploadReports_NotATimer()
    {
        // The bar shows what the upload reports while it runs, then 100 once it has succeeded; nothing
        // moves it on its own.
        string? during = null;
        IRenderedComponent<LyraUpload>? upload = null;
        upload = Render<LyraUpload>(parameters => parameters
            .Add(component => component.Display, LyraUploadDisplay.Field)
            .Add(component => component.Upload, async request =>
            {
                request.ReportProgress(37);
                await Task.Yield();
                during = upload!.Markup;
            }));

        upload.FindComponent<InputFile>().UploadFiles(InputFileContent.CreateFromText("hello", "note.txt", contentType: "text/plain"));

        Assert.Contains("aria-valuenow=\"37\"", during, StringComparison.Ordinal);
        upload.WaitForAssertion(() => Assert.Contains("aria-valuenow=\"100\"", upload.Markup, StringComparison.Ordinal));
    }

    // ---- 7B: the notification mark ----

    [Fact]
    public void NotificationMark_IsTheAlertDisc_OnTheFillAndInkOfTheSameIntention()
    {
        var mark = ShippedLookTests.Body(".lyra-notification__mark");
        Assert.Equal("var(--lyra-alert-icon)", ShippedLookTests.Value(mark, "block-size"));
        Assert.Equal("var(--lyra-radius-circle)", ShippedLookTests.Value(mark, "border-radius"));
        Assert.Equal("var(--lyra-color-info-bright)", ShippedLookTests.Value(mark, "--lyra-notification-mark-fill"));
        Assert.Equal("var(--lyra-color-on-bright)", ShippedLookTests.Value(mark, "--lyra-notification-mark-ink"));
        Assert.Equal("var(--lyra-color-success-bright)", ShippedLookTests.Value(ShippedLookTests.Body(".lyra-notification--success .lyra-notification__mark"), "--lyra-notification-mark-fill"));
        foreach (var (severity, fill) in new[] { ("warning", "warning"), ("danger", "danger") })
        {
            var body = ShippedLookTests.Body($".lyra-notification--{severity} .lyra-notification__mark");
            Assert.Equal($"var(--lyra-color-{fill}-deep)", ShippedLookTests.Value(body, "--lyra-notification-mark-fill"));
            Assert.Equal("var(--lyra-color-on-deep)", ShippedLookTests.Value(body, "--lyra-notification-mark-ink"));
        }

        Assert.Equal("var(--lyra-alert-glyph)", ShippedLookTests.Value(ShippedLookTests.Body(".lyra-notification__glyph"), "block-size"));
        Assert.DoesNotContain(ShippedLookTests.Rules(), rule => rule.Selector.Contains("lyra-notification", StringComparison.Ordinal) && Regex.IsMatch(rule.Body, @"border-inline-start|border-left\b"));
    }

    /// <summary>
    /// An appointment of the scheduler's day list is marked by the accent tint the week, month and
    /// time-grid appointments already carry, never by a side accent bar.
    /// </summary>
    [Fact]
    public void SchedulerDayList_TintsItsAppointmentsWithoutASideBar()
    {
        var item = ShippedLookTests.Body(".lyra-scheduler__appointments li");

        Assert.Equal("color-mix(in srgb, var(--lyra-color-accent) 12%, var(--lyra-color-surface))", ShippedLookTests.Value(item, "background"));
        Assert.Equal("var(--lyra-radius)", ShippedLookTests.Value(item, "border-radius"));
        Assert.DoesNotContain(ShippedLookTests.Rules(), rule => rule.Selector.Contains("lyra-scheduler", StringComparison.Ordinal) && Regex.IsMatch(rule.Body, @"border-inline-start|border-left\b"));
    }

    /// <summary>
    /// An appointment title breaks between words (hyphenated where the language allows), never inside
    /// one; only a word wider than the cell is cut with an ellipsis. In a cell, the move button is
    /// taken out of the flow into the corner of the time line, so the title keeps the whole width.
    /// </summary>
    [Fact]
    public void SchedulerAppointmentTitle_BreaksBetweenWords()
    {
        var title = ShippedLookTests.Body(".lyra-scheduler__appointment strong");

        Assert.DoesNotContain("overflow-wrap", title, StringComparison.Ordinal);
        Assert.DoesNotContain("word-break", title, StringComparison.Ordinal);
        Assert.Equal("auto", ShippedLookTests.Value(title, "hyphens"));
        Assert.Equal("hidden", ShippedLookTests.Value(title, "overflow"));
        Assert.Equal("ellipsis", ShippedLookTests.Value(title, "text-overflow"));
        Assert.Equal("100%", ShippedLookTests.Value(title, "max-inline-size"));

        const string Cells = ":is(.lyra-scheduler-grid, .lyra-week-view, .lyra-month-view)";
        Assert.Equal("absolute", ShippedLookTests.Value(ShippedLookTests.Body($"{Cells} .lyra-scheduler__move"), "position"));
        Assert.Equal("relative", ShippedLookTests.Value(ShippedLookTests.Body($"{Cells} .lyra-scheduler__appointment"), "position"));
        Assert.Contains("1em", ShippedLookTests.Value(ShippedLookTests.Body($"{Cells} .lyra-scheduler__appointment:has(> .lyra-scheduler__move) time"), "padding-inline-end"), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(LyraSeverity.Info)]
    [InlineData(LyraSeverity.Success)]
    [InlineData(LyraSeverity.Warning)]
    [InlineData(LyraSeverity.Danger)]
    public void NotificationMark_DrawsTheGlyphOfTheAlertOfTheSameSeverity(LyraSeverity severity)
    {
        var notification = Render<LyraNotification>(parameters => parameters
            .Add(component => component.Message, "Message")
            .Add(component => component.Severity, severity));
        var alert = Render<LyraAlert>(parameters => parameters
            .Add(component => component.Severity, severity)
            .AddChildContent("Message"));

        Assert.Equal(
            alert.Find(".lyra-alert__icon path").GetAttribute("d"),
            notification.Find(".lyra-notification__mark path").GetAttribute("d"));
    }

    // ---- T18 b, T17 c: the shell ----

    [Fact]
    public void ClosedSidebar_CollapsesItsMenuToARailThatKeepsTheIcons()
    {
        var sidebar = Render<LyraSidebar>(parameters => parameters
            .Add(component => component.Open, false)
            .Add(component => component.Collapse, LyraSidebarCollapse.Icons)
            .AddChildContent<LyraPanelMenu>(menu => menu
                .AddChildContent<LyraPanelMenuItem>(item => item
                    .Add(component => component.Text, "Journaux")
                    .Add(component => component.Href, "journaux")
                    .Add(component => component.Icon, (RenderFragment)(builder =>
                    {
                        builder.OpenComponent<LyraIcon>(0);
                        builder.AddAttribute(1, nameof(LyraIcon.Name), LyraIconName.Info);
                        builder.CloseComponent();
                    })))));

        Assert.Contains("lyra-panel-menu--icons", sidebar.Find(".lyra-panel-menu").ClassList);
        Assert.NotNull(sidebar.Find(".lyra-panel-menu__link svg"));
        Assert.Equal("Journaux", sidebar.Find(".lyra-panel-menu__text").TextContent.Trim());
    }

    [Fact]
    public void PanelMenu_MarksStatesByFillAndWeight_NeverByAnEdgeBar()
    {
        var current = ShippedLookTests.Body(".lyra-panel-menu [aria-current=\"page\"],\n.lyra-panel-menu__link--current");
        Assert.Equal("var(--lyra-color-accent-subtle)", ShippedLookTests.Value(current, "background"));
        Assert.Equal("var(--lyra-color-accent-strong)", ShippedLookTests.Value(current, "color"));
        Assert.Equal("600", ShippedLookTests.Value(current, "font-weight"));
        Assert.Equal("var(--lyra-color-surface-hover)", ShippedLookTests.Value(ShippedLookTests.Body(".lyra-panel-menu__link:hover"), "background"));

        var rail = ShippedLookTests.Body(".lyra-panel-menu--icons .lyra-panel-menu__group--open > .lyra-panel-menu__children");
        Assert.DoesNotContain("border-inline-start", rail, StringComparison.Ordinal);
        Assert.Contains("background", rail, StringComparison.Ordinal);
    }

    [Fact]
    public void AppBar_IsOneWrappingRow_ClosedByTheCardRule_WithAGhostBurger()
    {
        var header = ShippedLookTests.Body(".lyra-header");
        Assert.Equal("flex", ShippedLookTests.Value(header, "display"));
        Assert.Equal("center", ShippedLookTests.Value(header, "align-items"));
        Assert.Equal("var(--lyra-border-width) solid var(--lyra-card-border-color, var(--lyra-color-border))", ShippedLookTests.Value(header, "border-block-end"));
        Assert.Equal("0 1px 3px var(--lyra-elevation-shadow-soft, transparent)", ShippedLookTests.Value(header, "box-shadow"));

        var burger = ShippedLookTests.Body(".lyra-sidebar-toggle");
        Assert.Equal("transparent", ShippedLookTests.Value(burger, "background"));
        Assert.Equal("var(--lyra-control-height)", ShippedLookTests.Value(burger, "min-inline-size"));
        Assert.Equal("color-mix(in srgb, currentColor 14%, transparent)", ShippedLookTests.Value(ShippedLookTests.Body(".lyra-sidebar-toggle:hover"), "background"));

        // The account menu is closed at rest: its trigger says so and no menu is drawn.
        var menu = Render<LyraProfileMenu>(parameters => parameters
            .Add(component => component.SummaryContent, (RenderFragment)(builder => builder.AddContent(0, "AB"))));
        Assert.Equal("false", menu.Find(".lyra-profile-menu__trigger").GetAttribute("aria-expanded"));
        Assert.Empty(menu.FindAll("[role=menu]"));
    }

    /// <summary>An upload of several files bound to <paramref name="files"/>, with the options the test adds.</summary>
    private IRenderedComponent<LyraUpload> RenderMultipleUpload(
        IReadOnlyList<LyraUploadFile> files, Action<IReadOnlyList<LyraUploadFile>> filesChanged, Action<ComponentParameterCollectionBuilder<LyraUpload>>? configure = null) =>
        Render<LyraUpload>(parameters =>
        {
            parameters
                .Add(component => component.Multiple, true)
                .Add(component => component.Files, files)
                .Add(component => component.FilesChanged, filesChanged);
            configure?.Invoke(parameters);
        });

    private static HashSet<string> Declared(string body) =>
        Regex.Matches(body, @"(--lyra-[a-z0-9-]+)\s*:").Select(match => match.Groups[1].Value).ToHashSet(StringComparer.Ordinal);
}

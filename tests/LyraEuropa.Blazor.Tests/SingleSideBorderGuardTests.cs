using System.Text.RegularExpressions;
using LyraEuropa.Blazor.Components;

namespace LyraEuropa.Blazor.Tests;

/// <summary>
/// Liserés are forbidden by the owner's rule, narrowed on 2026-12-15 and applied to the whole library on 2026-12-16:
/// what is banned is an accent bar on the LEFT side of an element (the start side, <c>border-left</c> or
/// <c>border-inline-start</c>, a hard left inset or outer shadow, the "AI look"), not every line on one side. A full
/// frame, a rule at the bottom, the top or the right (the end side), the underline of the selected tab, the lines of
/// a table grid and a highlight along a top edge are not liserés. These tests read the shipped stylesheet and the theme
/// presets: no rule beyond SingleSideBorderAllowance draws a left bar, no sharp shadow draws one either, and the
/// lines the library drew before 1.14.4 (header, card, dialog, grid header and footer, and the others of
/// <see cref="TheLinesTakenOffByTheOldBlanketBan_AreDrawnAgain"/>) are drawn again.
/// </summary>
public sealed partial class SingleSideBorderGuardTests
{
    // A declaration that draws a line on the left side: the physical left or the logical start of the line.
    [GeneratedRegex(@"(?<![\w-])border-(?:left|inline-start)(?:-width)?\s*:\s*(?<value>[^;]+)", RegexOptions.CultureInvariant)]
    private static partial Regex LeftBorder();

    private static bool DrawsALine(string value)
    {
        var trimmed = value.Trim();
        return trimmed is not ("0" or "none" or "0 none" or "none 0" or "initial" or "unset" or "inherit")
            && !trimmed.StartsWith("0 ", StringComparison.Ordinal);
    }

    // A four-side shorthand of one border property: its one to four values may leave a single side drawn
    // (border-width: 0 0 0 2px, border-style: none none none solid, border-color: transparent transparent transparent red).
    [GeneratedRegex(@"(?<![\w-])border-(?<kind>width|style|color)\s*:\s*(?<value>[^;]+)", RegexOptions.CultureInvariant)]
    private static partial Regex FourSideShorthand();

    [GeneratedRegex(@"^[+-]?(?:0+\.?0*|\.0+)(?:[a-z]+|%)?$", RegexOptions.CultureInvariant | RegexOptions.IgnoreCase)]
    private static partial Regex ZeroLength();

    // The space-separated values of a declaration, a function such as var(...) or color-mix(...) kept whole.
    private static List<string> SpaceSeparated(string value)
    {
        var parts = new List<string>();
        var depth = 0;
        var start = 0;
        var text = value.Trim();
        for (var index = 0; index <= text.Length; index++)
        {
            var ch = index < text.Length ? text[index] : ' ';
            depth += ch == '(' ? 1 : ch == ')' ? -1 : 0;
            if (depth == 0 && char.IsWhiteSpace(ch))
            {
                if (index > start)
                {
                    parts.Add(text[start..index]);
                }

                start = index + 1;
            }
        }

        return parts;
    }

    // Whether a four-side shorthand leaves the left side (its fourth value) as the only one drawn.
    private static bool LeavesOnlyTheLeftSideDrawn(string kind, string value)
    {
        var values = SpaceSeparated(value.Replace("!important", string.Empty, StringComparison.OrdinalIgnoreCase));
        if (values.Count is < 2 or > 4)
        {
            return false;
        }

        // top, right, bottom, left, as CSS expands one to four values.
        string[] sides = values.Count switch
        {
            2 => [values[0], values[1], values[0], values[1]],
            3 => [values[0], values[1], values[2], values[1]],
            _ => [values[0], values[1], values[2], values[3]],
        };
        var drawn = sides.Select(side => kind switch
        {
            "width" => !ZeroLength().IsMatch(side),
            "style" => side is not ("none" or "hidden"),
            _ => side != "transparent",
        }).ToArray();
        return drawn[3] && drawn.Count(isDrawn => isDrawn) == 1;
    }

    /// <summary>Whether a rule body draws a bar on the left side only, through a side property or a four-side shorthand.</summary>
    internal static bool DrawsALeftBar(string body) =>
        LeftBorder().Matches(body).Any(match => DrawsALine(match.Groups["value"].Value))
        || FourSideShorthand().Matches(body).Any(match => LeavesOnlyTheLeftSideDrawn(match.Groups["kind"].Value, match.Groups["value"].Value));

    [Theory]
    [InlineData("border-width: 0 0 0 2px;", true)]
    [InlineData("border-style: none none none solid;", true)]
    [InlineData("border-color: transparent transparent transparent var(--lyra-color-accent);", true)]
    [InlineData("border-left: 2px solid red;", true)]
    [InlineData("border-left-width: 3px;", true)]
    [InlineData("border-inline-start: var(--lyra-border-width) solid var(--lyra-color-border);", true)]
    [InlineData("border-inline-start-width: 4px;", true)]
    [InlineData("border-width: 2px 0 0;", false)]
    [InlineData("border-width: 0 0 var(--lyra-border-width) 0;", false)]
    [InlineData("border-style: hidden solid hidden hidden;", false)]
    [InlineData("border-block-end: 1px solid red;", false)]
    [InlineData("border-block-end: 2px solid transparent; border-block-end-color: red;", false)]
    [InlineData("border-inline-end-width: 3px;", false)]
    [InlineData("border-width: 1px;", false)]
    [InlineData("border-width: 1px 2px;", false)]
    [InlineData("border-width: 0 2px 2px 0;", false)]
    [InlineData("border-width: 0 0 0 0;", false)]
    [InlineData("border-style: dashed;", false)]
    [InlineData("border-style: solid none;", false)]
    [InlineData("border-color: transparent;", false)]
    [InlineData("border-color: color-mix(in srgb, red 5%, transparent);", false)]
    [InlineData("border: 1px solid red;", false)]
    [InlineData("border-width: 0 2px 0 2px;", false)]
    [InlineData("border-inline-start: 0;", false)]
    [InlineData("border-left: none;", false)]
    [InlineData("--lyra-card-border-width: 0 0 0 2px;", false)]
    public void TheDetection_SeesEveryWayOfDrawingALeftBar(string body, bool drawsOne) =>
        Assert.Equal(drawsOne, DrawsALeftBar(body));

    [GeneratedRegex(@"(?<selector>[^{}]+)\{(?<body>[^{}]*)\}", RegexOptions.CultureInvariant)]
    private static partial Regex PlainRule();

    // The showcase stylesheet: the site draws no left bar either.
    private static string[] SiteLeftBarSelectors()
    {
        var path = Path.Combine(ShippedLookTests.RepositoryRoot(), "site", "LyraEuropa.Blazor.Showcase", "wwwroot", "app.css");
        var css = Regex.Replace(File.ReadAllText(path), @"/\*.*?\*/", " ", RegexOptions.Singleline | RegexOptions.CultureInvariant);
        return PlainRule().Matches(css)
            .Where(match => DrawsALeftBar(match.Groups["body"].Value))
            .Select(match => Regex.Replace(match.Groups["selector"].Value.Trim(), @"\s+", " "))
            .Order(StringComparer.Ordinal)
            .ToArray();
    }

    [Fact]
    public void NoShowcaseRule_DrawsALeftBar()
    {
        var found = SiteLeftBarSelectors();
        Assert.True(found.Length == 0, "Left-side bars in the showcase stylesheet (a left accent bar is a forbidden liseré): " + string.Join(" | ", found));
    }

    private static string[] LeftBarSelectors() => ShippedLookTests.Rules()
        .Where(rule => DrawsALeftBar(rule.Body))
        .SelectMany(rule => SplitSelectorList(rule.Selector))
        .Distinct(StringComparer.Ordinal)
        .Order(StringComparer.Ordinal)
        .ToArray();

    // The selectors of a list, split on the commas outside :is(), :where() and :not().
    private static IEnumerable<string> SplitSelectorList(string list) => CssListSplitter.SplitTopLevel(list);

    [Theory]
    [InlineData(".lyra-header")]
    [InlineData(".lyra-sidebar__panel")]
    [InlineData(".lyra-sidebar--end > .lyra-sidebar__panel")]
    [InlineData(".lyra-data-grid thead > tr > *")]
    [InlineData(":where(.lyra-data-grid) tfoot td")]
    [InlineData(".lyra-data-grid tbody > .lyra-data-grid__group-footer > td")]
    public void TheShellSurfacesAndTheGridBars_DrawNoLeftBar(string selector)
    {
        var body = ShippedLookTests.Body(selector);
        Assert.False(DrawsALeftBar(body), $"{selector} draws a bar on the left side: {body.Trim()}");
    }

    [Fact]
    public void TheEndSidebar_KeepsASoftShadowOnItsContentSide_NotALeftLine()
    {
        // The end sidebar sits on the right: its content side is its start edge, where a line would be a left bar.
        var panel = ShippedLookTests.Body(".lyra-sidebar--end > .lyra-sidebar__panel");
        Assert.Equal("0", ShippedLookTests.Value(panel, "border-inline-end"));
        Assert.StartsWith("-1px 0 3px", ShippedLookTests.Value(panel, "box-shadow"), StringComparison.Ordinal);
    }

    // The value a rule with exactly this selector gives to a property (any rule, a media query or a container one included).
    private static string? DeclaredBy(string selector, string property) => ShippedLookTests.Rules()
        .Where(rule => rule.Selector == selector && Regex.IsMatch(rule.Body, @"(?:^|;|\{)\s*" + Regex.Escape(property) + @"\s*:"))
        .Select(rule => ShippedLookTests.Value(rule.Body, property))
        .FirstOrDefault(value => DrawsALine(value));

    // Every line the old blanket ban took off in 1.14.4 and 1.15.0 though it was not on the left side, restored on 2026-12-16.
    [Theory]
    [InlineData(".lyra-header", "border-block-end")]
    [InlineData(".lyra-sidebar__panel", "border-inline-end")]
    [InlineData(".lyra-card__header", "border-bottom")]
    [InlineData(".lyra-card__footer", "border-top")]
    [InlineData(".lyra-accordion__item + .lyra-accordion__item", "border-block-start")]
    [InlineData(".lyra-dialog__header", "border-block-end")]
    [InlineData(".lyra-dialog__footer", "border-block-start")]
    [InlineData(".lyra-app-menu__extra", "border-block-end")]
    [InlineData(".lyra-settings-section--flat .lyra-settings-tile + .lyra-settings-tile", "border-block-start")]
    [InlineData(".lyra-wizard__actions", "border-block-start")]
    [InlineData(".lyra-data-list__item", "border-block-end")]
    [InlineData(".lyra-data-grid__bar--header", "border-block-end")]
    [InlineData(".lyra-data-grid__bar--footer", "border-block-start")]
    [InlineData(".lyra-data-grid thead > tr > *", "border-block-end")]
    [InlineData(":where(.lyra-data-grid) tfoot td", "border-block-start")]
    [InlineData(".lyra-data-grid tbody > .lyra-data-grid__group-footer > td", "border-block-start")]
    [InlineData(".lyra-gantt__names", "border-inline-end")]
    [InlineData(".lyra-gantt__names > .lyra-gantt__names-head", "border-block-end")]
    [InlineData(".lyra-mindmap__menu-separator", "border-top")]
    [InlineData(".lyra-description-list__item", "border-block-start")]
    [InlineData(".lyra-document-viewer__toolbar", "border-block-end")]
    [InlineData(".lyra-html-editor__toolbar, .lyra-html-editor__link", "border-block-end")]
    [InlineData(".lyra-html-editor__menu-separator", "border-block-start")]
    [InlineData(".lyra-html-editor__panel", "border-block-end")]
    [InlineData(".lyra-html-editor__palette", "border-block-start")]
    [InlineData(".lyra-html-editor__preview", "border-block-start")]
    [InlineData(".lyra-diff-viewer__bar", "border-block-end")]
    [InlineData(".lyra-code-editor__status", "border-block-start")]
    [InlineData(".lyra-code-block__header", "border-block-end")]
    [InlineData(".lyra-code-viewer__header", "border-block-end")]
    [InlineData(".lyra-unified-diff__body", "border-block-start")]
    [InlineData(".lyra-calendar__foot", "border-block-start")]
    [InlineData(".lyra-multi-select-compact__footer", "border-block-start")]
    [InlineData(".lyra-progress__segment:not(:last-child)", "border-inline-end")]
    [InlineData(".lyra-scheduler-grid__row--next-day > *", "border-block-start-color")]
    [InlineData(".lyra-scheduler-grid__table :is(td, th):has(+ .lyra-scheduler-grid__col--next-day)", "border-inline-end-color")]
    public void TheLinesTakenOffByTheOldBlanketBan_AreDrawnAgain(string selector, string property) =>
        Assert.True(DeclaredBy(selector, property) is not null, $"{selector} no longer draws {property}");

    [Fact]
    public void TheSplitButtonSeparator_IsTheEndBorderOfTheMainPart_NotAStartBorderOfTheToggle()
    {
        var separator = ShippedLookTests.Rules().Single(rule => rule.Selector == ".lyra-split-button:not(.lyra-split-button--ghost):not(.lyra-split-button--ghostdanger) > .lyra-split-button__main");
        Assert.Contains("color-mix(in srgb, var(--lyra-button-ink) 40%, transparent)", ShippedLookTests.Value(separator.Body, "border-inline-end"), StringComparison.Ordinal);
        Assert.False(DrawsALeftBar(ShippedLookTests.Rules().First(rule => rule.Selector == ".lyra-split-button__toggle" && rule.Body.Contains("border-inline-start", StringComparison.Ordinal)).Body));
    }

    [Fact]
    public void TheTopHighlights_AreBack_OnTheButtonTheAlertAndTheDefaultLayer()
    {
        // A highlight along the top edge is not a left bar (owner decision 2026-12-16).
        Assert.StartsWith("inset 0 1px 0 var(--lyra-elevation-highlight)", ShippedLookTests.Value(ShippedLookTests.Rules().First(rule => rule.Body.Contains("--lyra-button-shadow:", StringComparison.Ordinal)).Body, "--lyra-button-shadow"), StringComparison.Ordinal);
        Assert.Contains("inset 0 1px 0 rgb(255 255 255 / 14%)", ShippedLookTests.Value(ShippedLookTests.Body(".lyra-alert--solid"), "box-shadow"), StringComparison.Ordinal);
        Assert.Contains(LyraThemePresets.All, preset => preset.Shape.Concat(preset.DarkShape).Any(token => token.Key.EndsWith("shadow", StringComparison.Ordinal) && token.Value.Contains("inset 0 1px 0", StringComparison.Ordinal)));
    }

    [Fact]
    public void TheSpreadsheetCells_AreFramedOnAllFourSides()
    {
        var cell = ShippedLookTests.Body(".lyra-spreadsheet__table :is(th, td)");
        Assert.DoesNotMatch(@"border-width\s*:", cell);
        Assert.Matches(@"border:\s*var\(--lyra-border-width\) solid", cell);
        Assert.Equal("collapse", ShippedLookTests.Value(ShippedLookTests.Body(".lyra-spreadsheet__table"), "border-collapse"));
    }

    [Fact]
    public void TheSpreadsheetStickyHeaders_KeepTheirFrameWhileScrolling()
    {
        // A collapsed border belongs to the table and scrolls away from a sticky cell; the outline moves with it.
        var header = ShippedLookTests.Body(".lyra-spreadsheet__table :is(th, .lyra-spreadsheet__corner)");
        Assert.Equal("sticky", ShippedLookTests.Value(header, "position"));
        Assert.Equal("var(--lyra-border-width) solid var(--lyra-spreadsheet-line)", ShippedLookTests.Value(header, "outline"));
        Assert.Equal("calc(-1 * var(--lyra-border-width))", ShippedLookTests.Value(header, "outline-offset"));
    }

    [Fact]
    public void NoRule_StartsDrawingALeftBar()
    {
        var found = LeftBarSelectors();
        var added = found.Except(SingleSideBorderAllowance.Selectors, StringComparer.Ordinal).ToArray();
        Assert.True(added.Length == 0, "New left-side bars (a left accent bar is a forbidden liseré): " + string.Join(" | ", added));
    }

    [Fact]
    public void TheSelectedTab_IsUnderlinedOnAStripClosedByARule()
    {
        // Owner decision 2026-12-15: the look before 1.15.0 comes back; an underline is not a liseré.
        Assert.Equal("2px solid transparent", ShippedLookTests.Value(ShippedLookTests.Rules().Single(rule => rule.Selector == ".lyra-tabs__tab" && rule.Body.Contains("cursor", StringComparison.Ordinal)).Body, "border-block-end"));
        var selected = ShippedLookTests.Body(".lyra-tabs__tab[aria-selected=\"true\"]");
        Assert.Equal("var(--lyra-color-accent)", ShippedLookTests.Value(selected, "border-block-end-color"));
        Assert.DoesNotContain("background", selected, StringComparison.Ordinal);
        Assert.Equal("var(--lyra-border-width) solid var(--lyra-color-border)", ShippedLookTests.Value(ShippedLookTests.Body(".lyra-tabs__strip"), "border-block-end"));
    }

    [Fact]
    public void TheAllowance_ListsOnlyRulesThatStillDrawOne()
    {
        var found = LeftBarSelectors();
        var gone = SingleSideBorderAllowance.Selectors.Except(found, StringComparer.Ordinal).ToArray();
        Assert.True(gone.Length == 0, "Remove from SingleSideBorderAllowance, they no longer draw a line (allowance reason: " + SingleSideBorderAllowance.Reason + "): " + string.Join(" | ", gone));
    }

    // An inset shadow layer: the keyword `inset`.
    [GeneratedRegex(@"(?<![\w-])inset(?![\w-])", RegexOptions.CultureInvariant)]
    private static partial Regex InsetKeyword();

    [GeneratedRegex(@"(?<![\w.#-])[+-]?(?:\d+\.?\d*|\.\d+)(?:[a-z]+|%)?(?![\w.-])", RegexOptions.CultureInvariant)]
    private static partial Regex Length();

    // The layers of a shadow list: split on the commas outside parentheses (a colour such as rgb(0 0 0 / 5%) stays whole).
    private static IEnumerable<string> ShadowLayers(string value) => SplitSelectorList(value);

    private static double LengthNumber(string length) =>
        double.TryParse(new string(length.TakeWhile(ch => char.IsDigit(ch) || ch is '.' or '-' or '+').ToArray()),
            System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var number) ? number : double.NaN;

    // The horizontal offset of a sharp layer (no vertical offset, no blur), the inset ones counted the other way round
    // so that a positive number always means "drawn against the left edge" and a negative one "against the right edge";
    // null for any layer that is not sharp and purely horizontal (a top highlight, a ring, a blurred or diagonal shadow).
    private static double? SharpHorizontalOffset(string layer)
    {
        var lengths = Length().Matches(InsetKeyword().Replace(StripColors(layer), " ")).Take(3).Select(match => LengthNumber(match.Value)).ToArray();
        if (lengths.Length < 2 || lengths[0] == 0 || lengths[1] != 0 || (lengths.Length > 2 && lengths[2] != 0))
        {
            return null;
        }

        return InsetKeyword().IsMatch(layer) ? lengths[0] : -lengths[0];
    }

    /// <summary>
    /// Whether a shadow list draws a sharp bar along the left edge only: a layer with no vertical offset and no blur
    /// that sits against the left edge (inset and moved right, or outside and moved left) with no layer of the list
    /// against the right edge. A top highlight (<c>inset 0 1px 0</c>), a bottom shade, a ring (<c>0 0 0 1px</c>), a
    /// blurred or diagonal shadow and a frame drawn with one sharp layer per side (Octet's staircase, a text outline)
    /// are not left bars.
    /// </summary>
    internal static bool DrawsALeftShadowBar(string shadow)
    {
        var offsets = ShadowLayers(shadow).Select(SharpHorizontalOffset).Where(offset => offset is not null).Select(offset => offset!.Value).ToArray();
        return offsets.Any(offset => offset > 0) && !offsets.Any(offset => offset < 0);
    }

    [Theory]
    [InlineData("inset 2px 0 0 red", true)]
    [InlineData("inset 0.25rem 0 0 0 red, 0 1px 2px rgb(0 0 0 / 20%)", true)]
    [InlineData("-2px 0 0 red", true)]
    [InlineData("-0.1875rem 0 0 0 var(--lyra-color-text), 0 -0.1875rem 0 0 var(--lyra-color-text)", true)]
    [InlineData("-0.1875rem 0 0 0 var(--lyra-color-text), 0.1875rem 0 0 0 var(--lyra-color-text), 0 -0.1875rem 0 0 var(--lyra-color-text), 0 0.1875rem 0 0 var(--lyra-color-text)", false)]
    [InlineData("inset 0 1px 0 rgb(255 255 255 / 14%)", false)]
    [InlineData("inset 0 -0.125rem 0 rgb(0 0 0 / 10%)", false)]
    [InlineData("inset 0 0.1875rem 0 rgb(0 0 0 / 35%)", false)]
    [InlineData("inset -2px 0 0 red", false)]
    [InlineData("2px 0 0 red", false)]
    [InlineData("-1px 0 3px rgb(0 0 0 / 20%)", false)]
    [InlineData("inset 0.25rem 0.25rem 0.5rem rgb(0 0 0 / 30%)", false)]
    [InlineData("inset 0 0 0 1px red", false)]
    [InlineData("0 0 0 2px var(--lyra-color-surface)", false)]
    public void TheShadowDetection_SeesALeftBar_AndOnlyThat(string shadow, bool isALeftBar) =>
        Assert.Equal(isALeftBar, DrawsALeftShadowBar(shadow));

    private static string[] LeftShadowBars(IEnumerable<(string Source, string Value)> values) => values
        .Where(item => DrawsALeftShadowBar(item.Value))
        .Select(item => $"{item.Source.Replace("\n", " ", StringComparison.Ordinal)} => {item.Value.Trim()}")
        .Distinct(StringComparer.Ordinal)
        .Order(StringComparer.Ordinal)
        .ToArray();

    // The box-shadow and shadow-token declarations of the shipped stylesheet.
    private static string[] StylesheetLeftShadowBars() => LeftShadowBars(ShippedLookTests.Rules()
        .SelectMany(rule => rule.Body.Split(';')
            .Where(declaration => declaration.Contains(':', StringComparison.Ordinal) && declaration[..declaration.IndexOf(':', StringComparison.Ordinal)].Contains("shadow", StringComparison.Ordinal) && !declaration.Contains("text-shadow", StringComparison.Ordinal))
            .Select(declaration => (Source: rule.Selector, Value: declaration[(declaration.IndexOf(':', StringComparison.Ordinal) + 1)..]))));

    // The theme presets are written into the page at run time, outside the stylesheet: their shadow tokens are read too.
    private static string[] PresetLeftShadowBars() => LeftShadowBars(LyraThemePresets.All
        .SelectMany(preset => preset.Shape.Concat(preset.DarkShape)
            .Where(token => token.Key.Contains("shadow", StringComparison.Ordinal))
            .Select(token => (Source: $"{preset.Name} {token.Key}", token.Value))));

    // Removes functional colours (rgb(...), color-mix(...), var(...)) so their numbers are not read as offsets.
    private static string StripColors(string layer)
    {
        var text = layer;
        while (true)
        {
            var next = Regex.Replace(text, @"[\w-]+\([^()]*\)", " ", RegexOptions.CultureInvariant);
            if (next == text)
            {
                return text;
            }

            text = next;
        }
    }

    [Fact]
    public void NoRule_DrawsALeftShadowBar()
    {
        var found = StylesheetLeftShadowBars();
        Assert.True(found.Length == 0, "Shadows that draw a sharp bar along the left edge (a left accent bar is a forbidden liseré; a top highlight is allowed): " + string.Join(" | ", found));
    }

    [Fact]
    public void NoThemePreset_DrawsALeftShadowBar()
    {
        var found = PresetLeftShadowBars();
        Assert.True(found.Length == 0, "Theme tokens whose shadow draws a sharp bar along the left edge (a left accent bar is a forbidden liseré; a top highlight is allowed): " + string.Join(" | ", found));
    }
}

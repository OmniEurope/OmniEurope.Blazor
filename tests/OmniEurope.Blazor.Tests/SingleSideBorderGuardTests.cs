using System.Text.RegularExpressions;
using OmniEurope.Blazor.Components;

namespace OmniEurope.Blazor.Tests;

/// <summary>
/// Liserés (a border or a line on one side only of an element) are forbidden by the owner's rule. These tests
/// read the shipped stylesheet: the shell surfaces (header, sidebar panel) draw none, and no rule beyond the
/// allowed table-grid body lines (SingleSideBorderAllowance) may draw one; the header, footer and group-footer lines stay gone.
/// </summary>
public sealed partial class SingleSideBorderGuardTests
{
    // A declaration that draws a line on one side: a side shorthand or width with a value other than 0 or none.
    [GeneratedRegex(@"(?<![\w-])border-(?:top|right|bottom|left|inline-start|inline-end|block-start|block-end)(?:-width)?\s*:\s*(?<value>[^;]+)", RegexOptions.CultureInvariant)]
    private static partial Regex SideBorder();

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

    private static bool LeavesOneSideDrawn(string kind, string value)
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
        return sides.Count(side => kind switch
        {
            "width" => !ZeroLength().IsMatch(side),
            "style" => side is not ("none" or "hidden"),
            _ => side != "transparent",
        }) == 1;
    }

    /// <summary>Whether a rule body draws a line on one side only, through a side property or a four-side shorthand.</summary>
    internal static bool DrawsALineOnOneSide(string body) =>
        SideBorder().Matches(body).Any(match => DrawsALine(match.Groups["value"].Value))
        || FourSideShorthand().Matches(body).Any(match => LeavesOneSideDrawn(match.Groups["kind"].Value, match.Groups["value"].Value));

    [Theory]
    [InlineData("border-width: 0 0 0 2px;", true)]
    [InlineData("border-width: 2px 0 0;", true)]
    [InlineData("border-width: 0 0 var(--omni-border-width) 0;", true)]
    [InlineData("border-style: none none none solid;", true)]
    [InlineData("border-style: hidden solid hidden hidden;", true)]
    [InlineData("border-color: transparent transparent transparent var(--omni-color-accent);", true)]
    [InlineData("border-left: 2px solid red;", true)]
    [InlineData("border-inline-start: var(--omni-border-width) solid var(--omni-color-border);", true)]
    [InlineData("border-block-end: 1px solid red;", true)]
    [InlineData("border-inline-end-width: 3px;", true)]
    [InlineData("border-width: 1px;", false)]
    [InlineData("border-width: 1px 2px;", false)]
    [InlineData("border-width: 0 2px 2px 0;", false)]
    [InlineData("border-width: 0 0 0 0;", false)]
    [InlineData("border-style: dashed;", false)]
    [InlineData("border-style: solid none;", false)]
    [InlineData("border-color: transparent;", false)]
    [InlineData("border-color: color-mix(in srgb, red 5%, transparent);", false)]
    [InlineData("border: 1px solid red;", false)]
    [InlineData("border-inline-start: 0;", false)]
    [InlineData("border-block-end-width: 0;", false)]
    [InlineData("--omni-card-border-width: 0 0 0 2px;", false)]
    public void TheDetection_SeesEveryWayOfDrawingASingleSide(string body, bool drawsOne) =>
        Assert.Equal(drawsOne, DrawsALineOnOneSide(body));

    [GeneratedRegex(@"(?<selector>[^{}]+)\{(?<body>[^{}]*)\}", RegexOptions.CultureInvariant)]
    private static partial Regex PlainRule();

    // The showcase stylesheet: the site draws no liseré either.
    private static string[] SiteSingleSideSelectors()
    {
        var path = Path.Combine(ShippedLookTests.RepositoryRoot(), "site", "OmniEurope.Blazor.Showcase", "wwwroot", "app.css");
        var css = Regex.Replace(File.ReadAllText(path), @"/\*.*?\*/", " ", RegexOptions.Singleline | RegexOptions.CultureInvariant);
        return PlainRule().Matches(css)
            .Where(match => DrawsALineOnOneSide(match.Groups["body"].Value))
            .Select(match => Regex.Replace(match.Groups["selector"].Value.Trim(), @"\s+", " "))
            .Order(StringComparer.Ordinal)
            .ToArray();
    }

    [Fact]
    public void NoShowcaseRule_DrawsALineOnOneSide()
    {
        var found = SiteSingleSideSelectors();
        Assert.True(found.Length == 0, "Single-side borders in the showcase stylesheet (liserés are forbidden): " + string.Join(" | ", found));
    }

    private static string[] SingleSideSelectors() => ShippedLookTests.Rules()
        .Where(rule => DrawsALineOnOneSide(rule.Body))
        .SelectMany(rule => SplitSelectorList(rule.Selector))
        .Distinct(StringComparer.Ordinal)
        .Order(StringComparer.Ordinal)
        .ToArray();

    // The selectors of a list, split on the commas outside :is(), :where() and :not().
    private static IEnumerable<string> SplitSelectorList(string list) => CssListSplitter.SplitTopLevel(list);

    [Theory]
    [InlineData(".omni-header")]
    [InlineData(".omni-sidebar__panel")]
    [InlineData(".omni-sidebar--end > .omni-sidebar__panel")]
    public void TheShellSurfaces_DrawNoLineOnOneSide(string selector)
    {
        var body = ShippedLookTests.Body(selector);
        Assert.DoesNotMatch(SideBorder(), body);
    }

    [Theory]
    [InlineData(".omni-data-grid thead > tr > *")]
    [InlineData(":where(.omni-data-grid) tfoot td")]
    [InlineData(".omni-data-grid tbody > .omni-data-grid__group-footer > td")]
    public void TheGridHeaderAndFooters_DrawNoLineOnOneSide(string selector)
    {
        var body = ShippedLookTests.Body(selector);
        Assert.DoesNotMatch(SideBorder(), body);
    }

    [Fact]
    public void TheSpreadsheetCells_AreFramedOnAllFourSides()
    {
        var cell = ShippedLookTests.Body(".omni-spreadsheet__table :is(th, td)");
        Assert.DoesNotMatch(@"border-width\s*:", cell);
        Assert.Matches(@"border:\s*var\(--omni-border-width\) solid", cell);
        Assert.Equal("collapse", ShippedLookTests.Value(ShippedLookTests.Body(".omni-spreadsheet__table"), "border-collapse"));
    }

    [Fact]
    public void TheSpreadsheetStickyHeaders_KeepTheirFrameWhileScrolling()
    {
        // A collapsed border belongs to the table and scrolls away from a sticky cell; the outline moves with it.
        var header = ShippedLookTests.Body(".omni-spreadsheet__table :is(th, .omni-spreadsheet__corner)");
        Assert.Equal("sticky", ShippedLookTests.Value(header, "position"));
        Assert.Equal("var(--omni-border-width) solid var(--omni-spreadsheet-line)", ShippedLookTests.Value(header, "outline"));
        Assert.Equal("calc(-1 * var(--omni-border-width))", ShippedLookTests.Value(header, "outline-offset"));
    }

    [Fact]
    public void NoRule_StartsDrawingALineOnOneSide()
    {
        var found = SingleSideSelectors();
        var added = found.Except(SingleSideBorderAllowance.Selectors, StringComparer.Ordinal).ToArray();
        Assert.True(added.Length == 0, "New single-side borders (liserés are forbidden): " + string.Join(" | ", added));
    }

    [Fact]
    public void TheAllowance_ListsOnlyRulesThatStillDrawOne()
    {
        var found = SingleSideSelectors();
        var gone = SingleSideBorderAllowance.Selectors.Except(found, StringComparer.Ordinal).ToArray();
        Assert.True(gone.Length == 0, "Remove from SingleSideBorderAllowance, they no longer draw a line (allowance reason: " + SingleSideBorderAllowance.Reason + "): " + string.Join(" | ", gone));
    }

    // An inset shadow layer: the keyword `inset` with the two offsets that follow the colour-less lengths.
    [GeneratedRegex(@"(?<![\w-])inset(?![\w-])", RegexOptions.CultureInvariant)]
    private static partial Regex InsetKeyword();

    [GeneratedRegex(@"(?<![\w.#-])[+-]?(?:\d+\.?\d*|\.\d+)(?:[a-z]+|%)?(?![\w.-])", RegexOptions.CultureInvariant)]
    private static partial Regex Length();

    // The layers of a shadow list: split on the commas outside parentheses (a colour such as rgb(0 0 0 / 5%) stays whole).
    private static IEnumerable<string> ShadowLayers(string value) => SplitSelectorList(value);

    private static bool IsZeroLength(string length) =>
        double.TryParse(new string(length.TakeWhile(ch => char.IsDigit(ch) || ch is '.' or '-' or '+').ToArray()),
            System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var number) && number == 0;

    // A highlight line drawn inside one edge (inset 0 1px 0 ...) is a liseré too: any inset layer with a non-zero offset.
    private static string[] InsetLines() => OffsetInsetLayers(ShippedLookTests.Rules()
            .SelectMany(rule => rule.Body.Split(';').Select(declaration => (Source: rule.Selector, Value: declaration[(declaration.IndexOf(':', StringComparison.Ordinal) + 1)..]))))
        .Select(layer => $"{layer.Source} => {layer.Layer}")
        .Distinct(StringComparer.Ordinal)
        .Order(StringComparer.Ordinal)
        .ToArray();

    // The inset layers of the given shadow values that are moved off centre, with their lengths (x, y, then blur when given).
    private static IEnumerable<(string Source, string Layer, string[] Lengths)> OffsetInsetLayers(IEnumerable<(string Source, string Value)> values) => values
        .Where(item => InsetKeyword().IsMatch(item.Value))
        .SelectMany(item => ShadowLayers(item.Value)
            .Where(layer => InsetKeyword().IsMatch(layer))
            .Select(layer => (Source: item.Source.Replace("\n", " ", StringComparison.Ordinal), Layer: layer.Trim(), Lengths: Length().Matches(InsetKeyword().Replace(StripColors(layer), " ")).Take(3).Select(m => m.Value).ToArray()))
            .Where(layer => layer.Lengths.Length >= 2 && layer.Lengths.Take(2).Any(offset => !IsZeroLength(offset))));

    // The theme presets are written into the page at run time, outside the stylesheet: a sharp inset layer moved off
    // centre (no blur) draws a line along one edge there too. A blurred one (a pressed or carved relief) shades a
    // whole side and is not a line.
    private static string[] PresetInsetLines() => OffsetInsetLayers(OmniThemePresets.All
            .SelectMany(preset => preset.Shape.Concat(preset.DarkShape).Select(token => (Source: $"{preset.Name} {token.Key}", token.Value))))
        .Where(layer => layer.Lengths.Length == 2 || IsZeroLength(layer.Lengths[2]))
        .Select(layer => $"{layer.Source} => {layer.Layer}")
        .Distinct(StringComparer.Ordinal)
        .Order(StringComparer.Ordinal)
        .ToArray();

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
    public void NoRule_DrawsAnInsetLineOnOneSide()
    {
        var found = InsetLines();
        Assert.True(found.Length == 0, "Inset box-shadows with a non-zero offset draw a line on one side (liserés are forbidden; use an inset 0 0 0 Npx ring): " + string.Join(" | ", found));
    }

    [Fact]
    public void NoThemePreset_DrawsASharpInsetLineOnOneSide()
    {
        var found = PresetInsetLines();
        Assert.True(found.Length == 0, "Theme tokens with a sharp inset shadow moved off centre draw a line on one side (liserés are forbidden): " + string.Join(" | ", found));
    }
}

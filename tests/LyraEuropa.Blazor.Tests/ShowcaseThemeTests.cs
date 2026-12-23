using System.Text.RegularExpressions;
using LyraEuropa.Blazor.Components;
using LyraEuropa.Blazor.Showcase.Theming;

namespace LyraEuropa.Blazor.Tests;

/// <summary>
/// Guards the showcase against the two ways it could quietly start lying: a theme editor that no
/// longer exposes what the stylesheet ships, and a theme whose colors stop being readable.
/// </summary>
public sealed class ShowcaseThemeTests
{
    private static readonly string Root = ShippedLookTests.RepositoryRoot();

    [Fact]
    public void TokenReader_FindsEveryCustomPropertyTheStylesheetDeclares()
    {
        var css = StylesheetSource.Read();
        var declared = DeclaredRootTokens(css);
        var parsed = ThemeTokenReader.Parse(css).Select(token => token.Name).ToArray();

        Assert.NotEmpty(declared);
        Assert.Equal(declared, parsed);
    }

    /// <summary>
    /// The shape tokens of buttons, cards and headings are typography, elevation and shape, not
    /// colours: the editor must file them where a visitor looks for them.
    /// </summary>
    [Theory]
    [InlineData("--lyra-button-shadow", ThemeTokenGroup.Elevation)]
    [InlineData("--lyra-card-shadow", ThemeTokenGroup.Elevation)]
    [InlineData("--lyra-button-font-weight", ThemeTokenGroup.Typography)]
    [InlineData("--lyra-button-text-transform", ThemeTokenGroup.Typography)]
    [InlineData("--lyra-button-letter-spacing", ThemeTokenGroup.Typography)]
    [InlineData("--lyra-heading-font-family", ThemeTokenGroup.Typography)]
    [InlineData("--lyra-heading-text-transform", ThemeTokenGroup.Typography)]
    [InlineData("--lyra-button-border-width", ThemeTokenGroup.Shape)]
    [InlineData("--lyra-button-border-color", ThemeTokenGroup.Shape)]
    [InlineData("--lyra-color-accent", ThemeTokenGroup.Color)]
    [InlineData("--lyra-font-family", ThemeTokenGroup.Typography)]
    [InlineData("--lyra-button-press-shadow", ThemeTokenGroup.Elevation)]
    [InlineData("--lyra-button-press-transform", ThemeTokenGroup.Shape)]
    [InlineData("--lyra-card-background", ThemeTokenGroup.Shape)]
    [InlineData("--lyra-card-border-color", ThemeTokenGroup.Shape)]
    [InlineData("--lyra-card-radius", ThemeTokenGroup.Shape)]
    [InlineData("--lyra-alert-radius", ThemeTokenGroup.Shape)]
    [InlineData("--lyra-overlay-background", ThemeTokenGroup.Elevation)]
    [InlineData("--lyra-overlay-filter", ThemeTokenGroup.Elevation)]
    [InlineData("--lyra-overlay-shadow", ThemeTokenGroup.Elevation)]
    [InlineData("--lyra-layer-fill", ThemeTokenGroup.Elevation)]
    [InlineData("--lyra-layer-acrylic", ThemeTokenGroup.Elevation)]
    [InlineData("--lyra-layer-stroke", ThemeTokenGroup.Elevation)]
    [InlineData("--lyra-elevation-highlight", ThemeTokenGroup.Elevation)]
    [InlineData("--lyra-elevation-shadow-soft", ThemeTokenGroup.Elevation)]
    public void TokenReader_FilesTheShapeTokensUnderTheirFamily(string name, ThemeTokenGroup expected)
    {
        var token = Assert.Single(ThemeTokenReader.Parse($":root {{ {name}: x; }}"));
        Assert.Equal(expected, token.Group);
    }

    /// <summary>
    /// Pins the order in which the reader tries the families: the first family a name matches wins, an exact
    /// name of the elevation is not a colour although it starts like one, and a name no family claims is a colour.
    /// </summary>
    [Theory]
    [InlineData("--lyra-chart-series-shadow", ThemeTokenGroup.Chart)]
    [InlineData("--lyra-grid-header-radius", ThemeTokenGroup.Grid)]
    [InlineData("--lyra-mindmap-link-color", ThemeTokenGroup.Diagram)]
    [InlineData("--lyra-space-font-gap", ThemeTokenGroup.Spacing)]
    [InlineData("--lyra-shadow-lg", ThemeTokenGroup.Elevation)]
    [InlineData("--lyra-color-text-shadow", ThemeTokenGroup.Elevation)]
    [InlineData("--lyra-focus-ring", ThemeTokenGroup.Elevation)]
    [InlineData("--lyra-focus-ring-danger", ThemeTokenGroup.Elevation)]
    [InlineData("--lyra-focus-ring-inset", ThemeTokenGroup.Elevation)]
    [InlineData("--lyra-focus-ring-width", ThemeTokenGroup.Color)]
    [InlineData("--lyra-color-overlay", ThemeTokenGroup.Elevation)]
    [InlineData("--lyra-color-overlay-strong", ThemeTokenGroup.Color)]
    [InlineData("--lyra-scope-canvas", ThemeTokenGroup.Elevation)]
    [InlineData("--lyra-scope-page", ThemeTokenGroup.Elevation)]
    [InlineData("--lyra-z-dialog", ThemeTokenGroup.Elevation)]
    [InlineData("--lyra-z-font-layer", ThemeTokenGroup.Elevation)]
    [InlineData("--lyra-duration-fast", ThemeTokenGroup.Shape)]
    [InlineData("--lyra-duration-font-swap", ThemeTokenGroup.Shape)]
    [InlineData("--lyra-color-font-muted", ThemeTokenGroup.Color)]
    [InlineData("--lyra-color-border-strong", ThemeTokenGroup.Color)]
    [InlineData("--lyra-font-radius", ThemeTokenGroup.Typography)]
    [InlineData("--lyra-radius-lg", ThemeTokenGroup.Shape)]
    [InlineData("--lyra-chip-transform", ThemeTokenGroup.Shape)]
    [InlineData("--lyra-border-width", ThemeTokenGroup.Shape)]
    [InlineData("--lyra-input-background", ThemeTokenGroup.Shape)]
    [InlineData("--lyra-alert-fill-opacity", ThemeTokenGroup.Shape)]
    [InlineData("--lyra-scope-isolation", ThemeTokenGroup.Shape)]
    [InlineData("--lyra-scope-motion", ThemeTokenGroup.Shape)]
    [InlineData("--lyra-shell-background", ThemeTokenGroup.Shape)]
    [InlineData("--lyra-surface", ThemeTokenGroup.Color)]
    public void TokenReader_TriesTheFamiliesInOrder(string name, ThemeTokenGroup expected)
    {
        var token = Assert.Single(ThemeTokenReader.Parse($":root {{ {name}: x; }}"));
        Assert.Equal(expected, token.Group);
    }

    /// <summary>
    /// The theme hooks only some themes set are declared on the bare theme scope, not on
    /// <c>:root</c>: the reader takes that block too and files them with the shape of a theme, while a
    /// scope with a value (a mode block) is not a declaration of the catalogue.
    /// </summary>
    [Theory]
    [InlineData("--lyra-backdrop", ThemeTokenGroup.Elevation)]
    [InlineData("--lyra-scope-backdrop-size", ThemeTokenGroup.Elevation)]
    [InlineData("--lyra-scope-backdrop-position", ThemeTokenGroup.Elevation)]
    [InlineData("--lyra-scope-backdrop-repeat", ThemeTokenGroup.Elevation)]
    [InlineData("--lyra-card-filter", ThemeTokenGroup.Elevation)]
    [InlineData("--lyra-scrim-filter", ThemeTokenGroup.Elevation)]
    [InlineData("--lyra-dialog-background", ThemeTokenGroup.Shape)]
    [InlineData("--lyra-input-background", ThemeTokenGroup.Shape)]
    [InlineData("--lyra-scope-isolation", ThemeTokenGroup.Shape)]
    public void TokenReader_ReadsTheThemeHooksOfTheBareThemeScope(string name, ThemeTokenGroup expected)
    {
        var token = Assert.Single(ThemeTokenReader.Parse($"[data-lyra-theme] {{ {name}: none; }} [data-lyra-theme=\"dark\"] {{ --lyra-other: x; }}"));
        Assert.Equal(name, token.Name);
        Assert.Equal(expected, token.Group);

        var css = StylesheetSource.Read();
        Assert.Contains(ThemeTokenReader.Parse(css), parsed => parsed.Name == name);
    }

    /// <summary>
    /// Every size a density block declares is filed with the spacing, whatever its name: the alert's
    /// disc and glyph, the paddings, the gaps, the control height and font.
    /// </summary>
    [Fact]
    public void TokenReader_FilesEveryDensityScaledSizeUnderSpacing()
    {
        var css = StylesheetSource.Read();
        var tokens = ThemeTokenReader.Parse(css);
        var compact = Regex.Match(css, @"\[data-lyra-density=""compact""\] \{(?<body>[^}]*)\}").Groups["body"].Value;
        var scaled = Regex.Matches(compact, @"(?<name>--lyra-[a-z0-9-]+)\s*:").Select(match => match.Groups["name"].Value).ToArray();

        Assert.Contains("--lyra-alert-icon", scaled);
        Assert.Contains("--lyra-alert-glyph", scaled);
        Assert.Contains("--lyra-control-font", scaled);
        foreach (var name in scaled)
        {
            Assert.Equal(ThemeTokenGroup.Spacing, tokens.Single(token => token.Name == name).Group);
        }
    }

    /// <summary>
    /// A theme's shape is never filed with the colours: those are the palette's. The one exception is
    /// a token the palettes declare too (the border colour, which some themes derive differently),
    /// since it is a palette colour a theme retints.
    /// </summary>
    [Fact]
    public void TokenReader_KeepsEveryShapeTokenOfEveryThemeOutOfTheColours()
    {
        var css = StylesheetSource.Read();
        var catalogue = ThemeTokenReader.Parse(css).ToDictionary(token => token.Name, token => token.Group, StringComparer.Ordinal);
        var paletteTokens = LyraThemePalettes.All.SelectMany(palette => palette.Light.Keys.Concat(palette.Dark.Keys)).ToHashSet(StringComparer.Ordinal);
        var shapeTokens = LyraThemePresets.All.SelectMany(theme => theme.Shape.Keys.Concat(theme.DarkShape.Keys)).Distinct(StringComparer.Ordinal).ToArray();

        Assert.NotEmpty(shapeTokens);
        var misfiled = shapeTokens
            .Where(name => !paletteTokens.Contains(name))
            .Where(name => (catalogue.TryGetValue(name, out var group) ? group : Assert.Single(ThemeTokenReader.Parse($":root {{ {name}: x; }}")).Group) == ThemeTokenGroup.Color)
            .ToArray();
        Assert.True(misfiled.Length == 0, $"Shape tokens filed as colours: {string.Join(", ", misfiled)}");
    }

    [Fact]
    public void ShippedDarkTheme_OverridesItsTintedAndHighlightedSurfaces()
    {
        var css = StylesheetSource.Read();
        var darkTheme = Regex.Match(css, @"\[data-lyra-theme=""dark""\]\s*\{(?<body>[^}]*)\}");

        Assert.True(darkTheme.Success, "The shipped stylesheet has no explicit dark theme block.");
        foreach (var token in new[]
                 {
                     "--lyra-color-surface-highlight",
                     "--lyra-color-accent-subtle",
                     "--lyra-color-success-subtle",
                     "--lyra-color-warning-subtle",
                     "--lyra-color-danger-subtle"
                 })
        {
            Assert.Contains(token, darkTheme.Groups["body"].Value, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void ShippedLightTheme_KeepsRenderingMarginForFilledControls()
    {
        var css = StylesheetSource.Read();
        var tokens = ThemeTokenReader.Parse(css).ToDictionary(token => token.Name, token => token.DefaultValue);

        foreach (var (fill, over) in new[]
                 {
                     ("--lyra-color-accent", "--lyra-color-on-accent"),
                     ("--lyra-color-accent-strong", "--lyra-color-on-accent"),
                     ("--lyra-color-danger", "--lyra-color-on-danger"),
                     ("--lyra-color-success", "--lyra-color-on-success"),
                     ("--lyra-color-warning", "--lyra-color-on-warning")
                 })
        {
            var contrast = ThemeColor.Contrast(tokens[fill], tokens[over]);
            Assert.True(
                contrast >= 5.0,
                $"Shipped light theme: {over} over {fill} is {contrast:F2}, below the 5.0 rendering margin.");
        }
    }

    [Fact]
    public void EveryPalette_KeepsBodyTextReadableInBothModes()
    {
        foreach (var (preset, mode, tokens) in EveryPresetInBothModes())
        {
            var contrast = ResolvedContrast(tokens, "--lyra-color-text", "--lyra-color-surface");
            Assert.True(
                contrast >= 4.5,
                $"{preset.Name} in {mode}: body text contrast is {contrast:F2}, below the 4.5 minimum.");
        }
    }

    [Fact]
    public void EveryPalette_KeepsTheAccentVisibleAgainstItsSurface()
    {
        foreach (var (preset, mode, tokens) in EveryPresetInBothModes())
        {
            var contrast = ResolvedContrast(tokens, "--lyra-color-accent", "--lyra-color-surface");
            Assert.True(
                contrast >= 3.0,
                $"{preset.Name} in {mode}: accent contrast is {contrast:F2}, below the 3.0 minimum.");
        }
    }

    [Fact]
    public void EveryPalette_KeepsTextReadableOnFilledSurfaces()
    {
        foreach (var (preset, mode, tokens) in EveryPresetInBothModes())
        {
            foreach (var (fill, over) in new[]
                     {
                         ("--lyra-color-accent", "--lyra-color-on-accent"),
                         ("--lyra-color-accent-strong", "--lyra-color-on-accent"),
                         ("--lyra-color-danger", "--lyra-color-on-danger"),
                         ("--lyra-color-success", "--lyra-color-on-success"),
                         ("--lyra-color-warning", "--lyra-color-on-warning"),
                         ("--lyra-color-inverse-surface", "--lyra-color-on-inverse")
                     })
            {
                var contrast = ResolvedContrast(tokens, fill, over);
                Assert.True(
                    contrast >= 4.5,
                    $"{preset.Name} in {mode}: {over} over {fill} is {contrast:F2}, below the 4.5 minimum.");
            }
        }
    }

    /// <summary>
    /// The stylesheet writes text in the severity colours (badges, outlined alerts, validation
    /// messages), in the strong accent (links, tabs, ghost buttons, the accent badge) and in the muted
    /// colour on the muted surface: each of those pairs must read as body text does.
    /// </summary>
    [Fact]
    public void EveryPalette_KeepsEveryTextTheStylesheetWritesReadable()
    {
        (string Text, string Background)[] pairs =
        [
            ("--lyra-color-text-muted", "--lyra-color-surface"),
            ("--lyra-color-text-muted", "--lyra-color-surface-muted"),
            ("--lyra-color-accent-strong", "--lyra-color-surface"),
            ("--lyra-color-accent-strong", "--lyra-color-accent-subtle"),
            ("--lyra-color-success", "--lyra-color-surface"),
            ("--lyra-color-success", "--lyra-color-success-subtle"),
            ("--lyra-color-warning", "--lyra-color-surface"),
            ("--lyra-color-warning", "--lyra-color-warning-subtle"),
            ("--lyra-color-danger", "--lyra-color-surface"),
            ("--lyra-color-danger", "--lyra-color-danger-subtle")
        ];

        foreach (var (preset, mode, tokens) in EveryPresetInBothModes())
        {
            foreach (var (text, background) in pairs)
            {
                var contrast = ResolvedContrast(tokens, text, background);
                Assert.True(
                    contrast >= 4.5,
                    $"{preset.Name} in {mode}: {text} on {background} is {contrast:F2}, below the 4.5 minimum.");
            }
        }
    }

    /// <summary>
    /// A theme may tint its borders or draw them in its text colour, through a token reference or a
    /// <c>color-mix</c>. Resolved, they must stay at least as visible as the derived border of the
    /// palette generator, which mixes a third of the text into the surface.
    /// </summary>
    [Fact]
    public void EveryPalette_KeepsItsBordersVisible()
    {
        foreach (var (preset, mode, tokens) in EveryPresetInBothModes())
        {
            var border = ThemeTokenResolution.Resolve(tokens, tokens["--lyra-color-border"]);
            var contrast = ThemeColor.Contrast(border, tokens["--lyra-color-surface"]);
            Assert.True(
                contrast >= 1.7,
                $"{preset.Name} in {mode}: the border resolves to {border}, {contrast:F2} against the surface, below the 1.7 minimum.");
        }
    }

    /// <summary>
    /// The pairs above only protect what the stylesheet actually draws: every filled surface must
    /// take the text colour the generator picked for that very fill, never the accent's. Information
    /// and success sit on the bright fill with its dark ink, warning and danger on the deep fill with
    /// its light ink: the one rule buttons and alerts share (PLAN-004, T22 and T24).
    /// </summary>
    [Fact]
    public void FilledSurfaces_UseTheTextColourPickedForThem()
    {
        var css = StylesheetSource.Read();

        Assert.Matches(@"\.lyra-button \{[^}]*background: var\(--lyra-button-fill\)[^}]*color: var\(--lyra-button-ink\)", css);
        Assert.Matches(@"\.lyra-button--primary \{[^}]*--lyra-button-fill: var\(--lyra-color-accent-fill\)[^}]*--lyra-button-ink: var\(--lyra-color-on-accent-fill\)", css);
        Assert.Matches(@"\.lyra-button--info \{[^}]*--lyra-button-fill: var\(--lyra-color-info-bright\)[^}]*--lyra-button-ink: var\(--lyra-color-on-bright\)", css);
        Assert.Matches(@"\.lyra-button--success \{[^}]*--lyra-button-fill: var\(--lyra-color-success-bright\)[^}]*--lyra-button-ink: var\(--lyra-color-on-bright\)", css);
        Assert.Matches(@"\.lyra-button--warning \{[^}]*--lyra-button-fill: var\(--lyra-color-warning-deep\)[^}]*--lyra-button-ink: var\(--lyra-color-on-deep\)", css);
        Assert.Matches(@"\.lyra-button--danger \{[^}]*--lyra-button-fill: var\(--lyra-color-danger-deep\)[^}]*--lyra-button-ink: var\(--lyra-color-on-deep\)", css);
        Assert.Matches(@"\.lyra-button--ghost \{[^}]*--lyra-button-ink: var\(--lyra-color-accent-strong\)", css);
        Assert.Matches(@"\.lyra-alert--info \{[^}]*--lyra-alert-fill: var\(--lyra-color-info-bright\)[^}]*--lyra-alert-on: var\(--lyra-color-on-bright\)", css);
        Assert.Matches(@"\.lyra-alert--success \{[^}]*--lyra-alert-fill: var\(--lyra-color-success-bright\)[^}]*--lyra-alert-on: var\(--lyra-color-on-bright\)", css);
        Assert.Matches(@"\.lyra-alert--warning \{[^}]*--lyra-alert-fill: var\(--lyra-color-warning-deep\)[^}]*--lyra-alert-on: var\(--lyra-color-on-deep\)", css);
        Assert.Matches(@"\.lyra-alert--danger \{[^}]*--lyra-alert-fill: var\(--lyra-color-danger-deep\)[^}]*--lyra-alert-on: var\(--lyra-color-on-deep\)", css);
        Assert.Matches(@"\.lyra-alert--solid \{[^}]*background: color-mix\(in srgb, var\(--lyra-alert-fill\) var\(--lyra-alert-fill-opacity, 100%\), transparent\)[^}]*color: var\(--lyra-alert-on\)", css);
        Assert.Matches(@"\.lyra-tooltip__content \{[^}]*color: var\(--lyra-color-on-inverse\)", css);
    }

    [Fact]
    public void PaletteNames_AreUnique()
    {
        var names = LyraThemePresets.All.Select(preset => preset.Name).ToArray();
        Assert.Equal(names.Length, names.Distinct(StringComparer.Ordinal).Count());
    }

    /// <summary>Every shipped theme in light then in dark, with the tokens it draws in that mode.</summary>
    private static IEnumerable<(LyraThemePreset Preset, LyraAppearance Mode, IReadOnlyDictionary<string, string> Tokens)> EveryPresetInBothModes() =>
        LyraThemePresets.All.SelectMany(preset => new[] { LyraAppearance.Light, LyraAppearance.Dark }.Select(mode => (preset, mode, preset.For(mode))));

    /// <summary>The contrast of two tokens once each is resolved through the references and mixes of <paramref name="tokens"/>.</summary>
    private static double ResolvedContrast(IReadOnlyDictionary<string, string> tokens, string foreground, string background) =>
        ThemeColor.Contrast(ThemeTokenResolution.Resolve(tokens, tokens[foreground]), ThemeTokenResolution.Resolve(tokens, tokens[background]));

    /// <summary>
    /// Every custom property declared in a top-level block whose selector list starts with
    /// <c>:root</c> or is the bare theme scope <c>[data-lyra-theme]</c>, first occurrence order, read
    /// line by line from the unminified source: an independent reading of what the token reader
    /// parses from the same text.
    /// </summary>
    private static string[] DeclaredRootTokens(string css)
    {
        var names = new List<string>();
        var inRootBlock = false;
        var selectorNamesRoot = false;
        foreach (var line in css.ReplaceLineEndings("\n").Split('\n'))
        {
            if (!inRootBlock && (line.StartsWith(":root", StringComparison.Ordinal) || line == "[data-lyra-theme] {"))
            {
                selectorNamesRoot = true;
            }

            if (selectorNamesRoot && line.EndsWith('{'))
            {
                inRootBlock = true;
                selectorNamesRoot = false;
                continue;
            }

            if (inRootBlock && line == "}")
            {
                inRootBlock = false;
                continue;
            }

            var declaration = Regex.Match(line, @"^\s*(?<name>--lyra-[a-z0-9-]+)\s*:");
            if (inRootBlock && declaration.Success && !names.Contains(declaration.Groups["name"].Value))
            {
                names.Add(declaration.Groups["name"].Value);
            }
        }

        Assert.NotEmpty(names);
        return [.. names];
    }
}

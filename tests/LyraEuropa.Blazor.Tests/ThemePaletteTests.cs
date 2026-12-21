using Bunit;
using LyraEuropa.Blazor.Components;

namespace LyraEuropa.Blazor.Tests;

/// <summary>
/// Themes decide the shape, palettes the colours, and any palette paints any theme (PLAN-004 lots 4
/// to 6). The scope sends the combination to its script only when one of the two changes.
/// </summary>
public sealed class ThemePaletteTests : LyraBunitContext
{
    private const string ThemeModule = LyraModules.Theme;

    [Fact]
    public void A_palette_alone_sends_its_colours_and_no_shape()
    {
        var module = JSInterop.SetupModule(ThemeModule);
        var palette = ShippedThemes.Palette("Lagune");

        Render<LyraThemeScope>(parameters => parameters
            .Add(component => component.Palette, palette)
            .AddChildContent("Contenu"));

        var invocation = Assert.Single(module.Invocations["apply"]);
        Assert.Same(palette.Light, invocation.Arguments[1]);
        Assert.Same(palette.Dark, invocation.Arguments[2]);
        Assert.False(((IReadOnlyDictionary<string, string>)invocation.Arguments[1]!).ContainsKey("--lyra-radius"));
    }

    [Fact]
    public void A_theme_and_a_foreign_palette_send_the_palette_colours_under_the_theme_shape()
    {
        var module = JSInterop.SetupModule(ThemeModule);
        var halo = ShippedThemes.Preset("Halo");
        var braise = ShippedThemes.Palette("Braise");

        Render<LyraThemeScope>(parameters => parameters
            .Add(component => component.Preset, halo)
            .Add(component => component.Palette, braise)
            .AddChildContent("Contenu"));

        var invocation = Assert.Single(module.Invocations["apply"]);
        var light = (IReadOnlyDictionary<string, string>)invocation.Arguments[1]!;
        var dark = (IReadOnlyDictionary<string, string>)invocation.Arguments[2]!;
        Assert.Equal(braise.Light["--lyra-color-accent"], light["--lyra-color-accent"]);
        Assert.Equal(braise.Dark["--lyra-color-accent"], dark["--lyra-color-accent"]);
        Assert.Equal(halo.Shape["--lyra-button-radius"], light["--lyra-button-radius"]);
        Assert.Equal(halo.DarkShape["--lyra-card-background"], dark["--lyra-card-background"]);
        Assert.NotEqual(halo.DarkShape["--lyra-card-background"], light.GetValueOrDefault("--lyra-card-background"));
    }

    [Fact]
    public void Changing_only_the_palette_repaints_and_dropping_it_returns_to_the_theme_palette()
    {
        var module = JSInterop.SetupModule(ThemeModule);
        var galet = ShippedThemes.Preset("Galet");
        var prune = ShippedThemes.Palette("Prune");
        var scope = Render<LyraThemeScope>(parameters => parameters
            .Add(component => component.Preset, galet)
            .AddChildContent("Contenu"));

        scope.Render(parameters => parameters.Add(component => component.Palette, prune));
        Assert.Equal(2, module.Invocations["apply"].Count);
        var repainted = (IReadOnlyDictionary<string, string>)module.Invocations["apply"][1].Arguments[1]!;
        Assert.Equal(prune.Light["--lyra-color-accent"], repainted["--lyra-color-accent"]);

        scope.Render(parameters => parameters.Add(component => component.Palette, (LyraThemePalette?)null));
        Assert.Equal(3, module.Invocations["apply"].Count);
        Assert.Same(galet.Light, module.Invocations["apply"][2].Arguments[1]);
    }

    [Fact]
    public void A_scope_without_theme_nor_palette_paints_no_token()
    {
        // The default mode follows the system: the script is loaded only to resolve that mode
        // (data-lyra-theme-resolved), and paints nothing.
        var module = JSInterop.SetupModule(ThemeModule);

        Render<LyraThemeScope>(parameters => parameters.AddChildContent("Contenu"));

        Assert.Single(module.Invocations["followSystem"]);
        Assert.Empty(module.Invocations["apply"]);
        Assert.Empty(module.Invocations["clear"]);
    }

    [Fact]
    public void With_lays_the_shape_over_both_halves_and_the_dark_shape_over_the_dark_one()
    {
        var papier = ShippedThemes.Preset("Papier");
        var ocean = ShippedThemes.Palette("Océan");

        var painted = papier.With(ocean);

        Assert.Equal("Papier", painted.Name);
        Assert.Equal("var(--lyra-color-text)", painted.Light["--lyra-color-border"]);
        Assert.Equal(papier.DarkShape["--lyra-color-border"], painted.Dark["--lyra-color-border"]);
        Assert.Equal(ocean.Light["--lyra-color-surface"], painted.Light["--lyra-color-surface"]);
        Assert.Equal(ocean.Dark["--lyra-color-surface"], painted.Dark["--lyra-color-surface"]);
    }

    /// <summary>
    /// PLAN-004 T23: the dark shape reaches the dark half only. Galet, Halo, Néon, Papier, Nénuphar, Velours,
    /// Relief, Givre and Trou noir give their cards other tokens in dark mode than in light mode; every other
    /// theme gives the same.
    /// </summary>
    [Fact]
    public void Only_the_themes_with_a_dark_card_shape_change_their_card_tokens_in_dark_mode()
    {
        string[] withDarkCards = ["Galet", "Halo", "Néon", "Papier", "Nénuphar", "Velours", "Relief", "Givre", "Trou noir"];

        foreach (var preset in LyraThemePresets.All)
        {
            var cardTokens = preset.Light.Keys.Concat(preset.Dark.Keys)
                .Where(key => key.StartsWith("--lyra-card-", StringComparison.Ordinal))
                .Distinct(StringComparer.Ordinal)
                .ToArray();
            Assert.NotEmpty(cardTokens);
            var differs = cardTokens.Any(key => preset.Light.GetValueOrDefault(key) != preset.Dark.GetValueOrDefault(key));

            Assert.True(differs == withDarkCards.Contains(preset.Name), $"{preset.Name}: card tokens differ between light and dark = {differs}.");
        }
    }

    /// <summary>
    /// PLAN-004 T5: Rétro's hard shadow starts with a ring of the surface colour, so a button filled
    /// with the text colour does not merge with its offset shadow of the same colour.
    /// </summary>
    [Fact]
    public void Retro_button_shadow_rings_the_surface_before_its_offset_shadow()
    {
        var retro = ShippedThemes.Preset("Rétro");

        Assert.StartsWith("0 0 0 2px var(--lyra-color-surface),", retro.Shape["--lyra-button-shadow"], StringComparison.Ordinal);
    }

    /// <summary>
    /// PLAN-004 T9: each theme presses its buttons its own way. The stylesheet's defaults
    /// (<c>translateY(1px)</c>, and the button's own shadow) stand in for a token a theme omits.
    /// </summary>
    [Fact]
    public void Every_theme_gives_a_distinct_press_couple()
    {
        var couples = LyraThemePresets.All
            .Select(preset => (
                Transform: preset.Light.GetValueOrDefault("--lyra-button-press-transform", "translateY(1px)"),
                Shadow: preset.Light.GetValueOrDefault("--lyra-button-press-shadow") ?? preset.Light.GetValueOrDefault("--lyra-button-shadow", string.Empty)))
            .ToArray();

        Assert.Equal(LyraThemePresets.All.Count, couples.Length);
        Assert.Equal(LyraThemePresets.All.Count, couples.Distinct().Count());
    }

    /// <summary>
    /// The values the reference mockup produces for the palette <c>Essentiel</c> in light mode. A
    /// difference means the generator was not ported faithfully (PLAN-004 lot 4 control).
    /// </summary>
    [Theory]
    // The accent fill is one colour for both modes since recette R-053 (decided 2026-09-21):
    // #4340d2 lightened until it clears 3:1 on the dark surface too, so it departs from the mockup.
    [InlineData("--lyra-color-accent-fill", "#5e5cd8")]
    [InlineData("--lyra-color-info-fill", "#2196f3")]
    [InlineData("--lyra-color-danger-fill", "#f44336")]
    [InlineData("--lyra-color-success-fill", "#48a64c")]
    [InlineData("--lyra-color-warning-fill", "#d07c00")]
    [InlineData("--lyra-color-accent-fill-hover", "#4b4aad")]
    [InlineData("--lyra-color-accent-fill-active", "#3e3d8f")]
    [InlineData("--lyra-color-neutral-fill", "#e4e3eb")]
    [InlineData("--lyra-color-neutral-fill-hover", "#d4d3da")]
    [InlineData("--lyra-color-neutral-fill-active", "#c7c6cd")]
    [InlineData("--lyra-color-info-bright", "#2196f3")]
    [InlineData("--lyra-color-success-bright", "#48a64c")]
    [InlineData("--lyra-color-warning-deep", "#a26000")]
    [InlineData("--lyra-color-danger-deep", "#d13a2e")]
    public void The_default_palette_matches_the_reference_mockup_in_light_mode(string token, string expected)
    {
        var palette = ShippedThemes.Palette("Essentiel");

        Assert.Equal(expected, palette.Light[token]);
    }

    /// <summary>
    /// The catalogues are open: a theme or a palette may be added or removed at any time (owner
    /// decision of 2026-09-30), so no size is written here or anywhere else. What holds whatever their
    /// size: the shipped look comes first, names are unique, and every theme names a palette of its own.
    /// </summary>
    [Fact]
    public void The_catalogues_put_the_default_first_and_each_theme_names_a_palette_of_its_own()
    {
        Assert.NotEmpty(LyraThemePresets.All);
        Assert.True(LyraThemePalettes.All.Count >= LyraThemePresets.All.Count, "Fewer palettes than themes: two themes would share their default palette.");
        Assert.Equal("Essentiel", LyraThemePresets.All[0].Name);
        Assert.Equal("Essentiel", LyraThemePalettes.All[0].Name);
        Assert.Equal(LyraThemePresets.All.Count, LyraThemePresets.All.Select(preset => preset.Name).Distinct(StringComparer.Ordinal).Count());
        Assert.Equal(LyraThemePalettes.All.Count, LyraThemePalettes.All.Select(palette => palette.Name).Distinct(StringComparer.Ordinal).Count());

        var defaults = ThemeCatalog.All.Select(theme => theme.DefaultPalette).ToArray();
        Assert.Equal(defaults.Length, defaults.Distinct(StringComparer.Ordinal).Count());
        Assert.All(defaults, name => Assert.Contains(LyraThemePalettes.All, palette => palette.Name == name));
        Assert.All(LyraThemePresets.All, preset =>
        {
            Assert.NotEmpty(preset.Light);
            Assert.All(preset.Light.Keys, key => Assert.True(preset.Dark.ContainsKey(key), $"{preset.Name}: {key} has no dark value."));
            Assert.All(preset.Dark.Keys, key => Assert.True(
                preset.Light.ContainsKey(key) || preset.DarkShape.ContainsKey(key),
                $"{preset.Name}: {key} has no light value and is not a dark-only shape token."));
            Assert.Same(preset.Dark, preset.For(LyraAppearance.Dark));
            Assert.Same(preset.Light, preset.For(LyraAppearance.System));
        });
    }

    /// <summary>
    /// Ten themes that differed only by a detail would be one theme ten times: every pair differs on
    /// at least three of the tokens that decide how things are drawn (PLAN-004 lot 6). The headings
    /// count since PLAN-009: Ardoise then lost its button shadow, as announced, and would otherwise
    /// differ from Épure by its font and its capitals alone, where their titles are drawn apart
    /// (spaced capitals against very large bold).
    /// </summary>
    [Fact]
    public void Every_pair_of_themes_differs_on_at_least_three_shape_tokens()
    {
        string[] shapeTokens =
        [
            "--lyra-radius", "--lyra-button-radius", "--lyra-card-radius", "--lyra-border-width",
            "--lyra-card-shadow", "--lyra-button-shadow", "--lyra-font-family", "--lyra-button-text-transform",
            "--lyra-heading-text-transform", "--lyra-heading-font-weight",
        ];
        var themes = LyraThemePresets.All;
        for (var first = 0; first < themes.Count; first++)
        {
            for (var second = first + 1; second < themes.Count; second++)
            {
                var differing = shapeTokens.Count(token =>
                    themes[first].Shape.GetValueOrDefault(token, "default") != themes[second].Shape.GetValueOrDefault(token, "default"));
                Assert.True(differing >= 3, $"{themes[first].Name} and {themes[second].Name} differ on {differing} shape tokens only.");
            }
        }
    }

    /// <summary>
    /// A shape follows any palette only if it writes no colour of its own. Neutral black and white
    /// (shadows, Trou noir's deep page mixed into the surface) are the one tolerated exception
    /// (PLAN-004 lot 6).
    /// </summary>
    [Fact]
    public void No_theme_shape_writes_a_colour_of_its_own()
    {
        foreach (var theme in ThemeCatalog.All)
        {
            foreach (var (name, value) in theme.Shape.Concat(theme.DarkShape))
            {
                var neutral = value.Replace("rgb(0 0 0 /", string.Empty, StringComparison.Ordinal)
                    .Replace("rgb(255 255 255 /", string.Empty, StringComparison.Ordinal)
                    .Replace("0 0 #0000", string.Empty, StringComparison.Ordinal);
                Assert.False(neutral.Contains('#', StringComparison.Ordinal) || neutral.Contains("rgb(", StringComparison.Ordinal),
                    $"{theme.Name}: {name} writes a colour of its own ({value}).");
            }
        }
    }

    /// <summary>
    /// A badge variant carries a meaning, not a colour (RET-002 n°17): in every palette and mode, the
    /// success, warning and danger fills stay apart. The distance is CIE76 in CIELAB (D65). Around 2.3
    /// is the just noticeable difference and up to 10 reads as a difference seen at a glance; 20, twice
    /// that upper bound, is required so that two fills side by side read as two colours, not as two
    /// shades of one.
    /// </summary>
    [Fact]
    public void Every_palette_keeps_its_severities_apart_in_both_modes()
    {
        string[] severities = ["success", "warning", "danger"];
        foreach (var palette in LyraThemePalettes.All)
        {
            foreach (var mode in new[] { LyraAppearance.Light, LyraAppearance.Dark })
            {
                var tokens = palette.For(mode);
                for (var first = 0; first < severities.Length; first++)
                {
                    for (var second = first + 1; second < severities.Length; second++)
                    {
                        var distance = DeltaE(tokens[$"--lyra-color-{severities[first]}-fill"], tokens[$"--lyra-color-{severities[second]}-fill"]);
                        Assert.True(distance >= 20, $"{palette.Name} in {mode}: {severities[first]} and {severities[second]} fills are {distance:F1} apart in CIELAB.");
                    }
                }
            }
        }
    }

    private static double DeltaE(string first, string second)
    {
        var (l1, a1, b1) = Lab(first);
        var (l2, a2, b2) = Lab(second);
        return Math.Sqrt(Math.Pow(l1 - l2, 2) + Math.Pow(a1 - a2, 2) + Math.Pow(b1 - b2, 2));
    }

    private static (double L, double A, double B) Lab(string hex)
    {
        var (r, g, b) = ThemeColor.Parse(hex);
        var (lr, lg, lb) = (Linear(r), Linear(g), Linear(b));
        var x = Pivot(((lr * 0.4124) + (lg * 0.3576) + (lb * 0.1805)) / 0.95047);
        var y = Pivot((lr * 0.2126) + (lg * 0.7152) + (lb * 0.0722));
        var z = Pivot(((lr * 0.0193) + (lg * 0.1192) + (lb * 0.9505)) / 1.08883);
        return ((116 * y) - 16, 500 * (x - y), 200 * (y - z));

        static double Linear(int channel)
        {
            var value = channel / 255d;
            return value <= 0.04045 ? value / 12.92 : Math.Pow((value + 0.055) / 1.055, 2.4);
        }

        static double Pivot(double value) => value > 0.008856 ? Math.Cbrt(value) : (7.787 * value) + (16d / 116);
    }

    /// <summary>
    /// Relief, Givre, Aplat, Épure and Trou noir draw their surfaces with relief, translucency, fill or a
    /// faint veil alone, where the shipped ring (the accent at 28 % opacity) can vanish: each draws a solid ring instead, a ring of
    /// the surface then an opaque ring of a colour that clears 3:1 on it (the accent, or the text).
    /// </summary>
    [Theory]
    [InlineData("Relief")]
    [InlineData("Givre")]
    [InlineData("Aplat")]
    [InlineData("Épure")]
    [InlineData("Trou noir")]
    public void The_style_themes_draw_a_solid_focus_ring(string name)
    {
        var ring = ShippedThemes.Preset(name).Shape["--lyra-focus-ring"];

        Assert.Matches(@"^0 0 0 2px var\(--lyra-color-surface\), 0 0 0 [34]px var\(--lyra-color-(accent|text)\)$", ring);
        foreach (var palette in LyraThemePalettes.All)
        {
            foreach (var mode in new[] { LyraAppearance.Light, LyraAppearance.Dark })
            {
                var tokens = palette.For(mode);
                var colour = ring.Contains("--lyra-color-accent", StringComparison.Ordinal) ? tokens["--lyra-color-accent"] : tokens["--lyra-color-text"];
                Assert.True(ThemeColor.Contrast(colour, tokens["--lyra-color-surface"]) >= 3.0, $"{name} + {palette.Name} in {mode}: focus ring below 3:1.");
            }
        }
    }

    [Fact]
    public void A_palette_without_a_dark_accent_of_its_own_paints_its_buttons_one_colour_in_both_modes()
    {
        // recette R-053: the primary button is the same colour in light and dark by default.
        foreach (var palette in LyraThemePalettes.All.Where(entry => entry.Name != "Mono"))
        {
            Assert.Equal(palette.Light["--lyra-color-accent-fill"], palette.Dark["--lyra-color-accent-fill"]);
        }
    }
}

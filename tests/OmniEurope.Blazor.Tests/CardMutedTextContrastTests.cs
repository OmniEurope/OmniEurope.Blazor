using System.Globalization;
using OmniEurope.Blazor.Components;

namespace OmniEurope.Blazor.Tests;

/// <summary>
/// The muted text (<c>--omni-color-text-muted</c>) is drawn on the card fill as much as on the page: the label
/// and detail of <c>OmniStatTile</c> lie on <c>--omni-card-background</c>, the hint of a setting
/// (<c>.omni-settings-hint</c>) on the settings tile laid on the card (6 % of the text over the card fill, 10 %
/// when hovered, <c>Styles/10-editors-settings.css</c>). A theme may tint that fill away from the page (Aplat
/// lays a third of the accent in it), so the muted ink must read at 4.5:1 on the card and on both tile fills,
/// in every theme with every palette, in both modes, and with an accent of the user's own (the Pastel accent
/// of dark mode, <c>#b458d2</c>, measured at 4.39:1 dark and 3.61:1 light on 1.15.3, and other hues).
/// Measured without the contrast waivers: the muted ink is a token the engine computes, not a style choice.
/// </summary>
public sealed class CardMutedTextContrastTests
{
    private const double Text = 4.5;

    /// <summary>The settings tile at rest and hovered: a share of the text colour over the card fill.</summary>
    private static readonly (string Name, double TextShare)[] TileFills = [("settings tile", 0.06), ("hovered settings tile", 0.10)];

    /// <summary>Accents a user may choose, laid on the surfaces of every palette: the reported one first.</summary>
    private static readonly string[] UserAccents = ["#b458d2", "#ffd400", "#00c853", "#e53935", "#1a237e", "#ff6fc1"];

    [Theory]
    [MemberData(nameof(ThemeContrastMatrixTests.Sets), MemberType = typeof(ThemeContrastMatrixTests))]
    public void Muted_text_reads_on_the_card_and_on_the_settings_tiles_laid_on_it(string themeName, string paletteName, OmniAppearance mode)
    {
        var failures = Shortfalls(ThemeTokenResolution.TokensOf(themeName, paletteName, mode));

        Assert.True(failures.Count == 0, $"{themeName} + {paletteName} in {mode}:\n{string.Join('\n', failures)}");
    }

    /// <summary>The themes, each painted with every palette of the catalogue whose accent is replaced by a user accent.</summary>
    public static TheoryData<string, string> UserAccentSets()
    {
        var sets = new TheoryData<string, string>();
        foreach (var theme in OmniThemePresets.All)
        {
            foreach (var accent in UserAccents)
            {
                sets.Add(theme.Name, accent);
            }
        }

        return sets;
    }

    [Theory]
    [MemberData(nameof(UserAccentSets))]
    public void Muted_text_reads_on_a_card_tinted_by_a_user_accent(string themeName, string accent)
    {
        var theme = OmniThemePresets.All.Single(entry => entry.Name == themeName);
        var failures = new List<string>();
        foreach (var definition in PaletteCatalog.All)
        {
            var palette = ThemePresetFactory.CreatePalette(definition with { Accent = accent, DarkAccent = accent });
            foreach (var mode in new[] { OmniAppearance.Light, OmniAppearance.Dark })
            {
                failures.AddRange(Shortfalls(theme.With(palette).For(mode)).Select(line => $"{definition.Name} surfaces in {mode}: {line}"));
            }
        }

        Assert.True(failures.Count == 0, $"{themeName} with accent {accent}:\n{string.Join('\n', failures)}");
    }

    /// <summary>The shortfalls of the muted ink on the card fill and on the settings tiles laid on it.</summary>
    private static List<string> Shortfalls(IReadOnlyDictionary<string, string> tokens)
    {
        var surface = ThemeTokenResolution.Resolve(tokens, tokens["--omni-color-surface"]);
        var text = ThemeTokenResolution.Resolve(tokens, tokens["--omni-color-text"]);
        var muted = ThemeTokenResolution.Resolve(tokens, tokens["--omni-color-text-muted"]);
        // A theme that sets no card fill keeps the shipped one, the layer fill (Styles/02-theme-tokens.css); a
        // translucent card is read over the page surface (its backdrop is measured by ThemeContrastMatrixTests).
        var card = ThemeTokenResolution.ResolveOver(tokens, tokens.GetValueOrDefault("--omni-card-background", "var(--omni-layer-fill)"), surface);

        var grounds = new List<(string Name, string Color)> { ("card", card) };
        grounds.AddRange(TileFills.Select(tile => (tile.Name, ThemeColor.Mix(text, card, tile.TextShare))));

        var failures = new List<string>();
        foreach (var (name, color) in grounds)
        {
            var contrast = ThemeColor.Contrast(muted, color);
            if (contrast < Text)
            {
                failures.Add(string.Create(CultureInfo.InvariantCulture, $"--omni-color-text-muted ({muted}) on the {name} ({color}): {contrast:F2}, below {Text:F1}"));
            }
        }

        return failures;
    }
}

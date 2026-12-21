using LyraEuropa.Blazor.Components;

namespace LyraEuropa.Blazor.Showcase.Examples.Foundations;

/// <summary>Four scopes with a fixed look: a theme and a palette, or one of them alone, in light or dark.</summary>
public partial class ThemeCombinationsExample
{
    /// <summary>
    /// A theme with a palette that is not its own, the same in dark, a theme with its own palette, and a
    /// palette alone over the shipped shape. Looked up by name so a renamed catalogue entry fails loudly
    /// here instead of quietly showing something else.
    /// </summary>
    private static readonly Sample[] Samples =
    [
        new(Theme("Galet"), Palette("Braise"), LyraAppearance.Light, "Theme Galet, palette Braise"),
        new(Theme("Néon"), Palette("Essentiel"), LyraAppearance.Dark, "Theme Néon, palette Essentiel"),
        new(Theme("Papier"), null, LyraAppearance.Light, "Theme Papier, its own palette"),
        new(null, Palette("Lagune"), LyraAppearance.System, "Palette Lagune, shipped shape")
    ];

    private static LyraThemePreset Theme(string name) => LyraThemePresets.All.Single(theme => theme.Name == name);

    private static LyraThemePalette Palette(string name) => LyraThemePalettes.All.Single(palette => palette.Name == name);

    /// <summary>One scope of the example.</summary>
    private sealed record Sample(LyraThemePreset? Theme, LyraThemePalette? Palette, LyraAppearance Appearance, string Caption);
}

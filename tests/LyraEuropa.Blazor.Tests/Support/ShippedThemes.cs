using LyraEuropa.Blazor.Components;

namespace LyraEuropa.Blazor.Tests;

/// <summary>The shipped themes and palettes, looked up by the name the catalogue gives them.</summary>
internal static class ShippedThemes
{
    public static LyraThemePreset Preset(string name) => LyraThemePresets.All.Single(entry => entry.Name == name);

    public static LyraThemePalette Palette(string name) => LyraThemePalettes.All.Single(entry => entry.Name == name);
}

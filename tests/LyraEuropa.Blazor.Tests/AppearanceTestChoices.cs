using Bunit;
using LyraEuropa.Blazor.Components;

namespace LyraEuropa.Blazor.Tests;

/// <summary>
/// The look choices the appearance suites start from, looked up by their shipped name, and the
/// theme, palette and font an appearance window is handed as parameters, and the flagged language list of the app menu.
/// </summary>
internal static class AppearanceTestChoices
{
    internal static LyraThemePreset Theme(string name) => ShippedThemes.Preset(name);

    internal static LyraThemePalette Palette(string name) => ShippedThemes.Palette(name);

    internal static LyraThemeFont Font(string name) => LyraThemeFonts.All.Single(item => item.Name == name);

    internal static ComponentParameterCollectionBuilder<LyraAppearanceWindow> WithLook(
        this ComponentParameterCollectionBuilder<LyraAppearanceWindow> parameters,
        LyraThemePreset? theme,
        LyraThemePalette? palette,
        LyraThemeFont? font) =>
        parameters
            .Add(component => component.Preset, theme)
            .Add(component => component.Palette, palette)
            .Add(component => component.Font, font);

    internal static ComponentParameterCollectionBuilder<LyraAppMenu> WithFlaggedFrenchAndEnglish(
        this ComponentParameterCollectionBuilder<LyraAppMenu> parameters) =>
        parameters
            .Add(component => component.Languages, [new LyraAppMenuLanguage("fr", "Français", "flags/fr.svg"), new LyraAppMenuLanguage("en", "English")])
            .Add(component => component.Language, "fr")
            .Add(component => component.ShowFlags, true);
}


namespace LyraEuropa.Blazor.Components;

/// <summary>
/// The theme, palette, font and backdrop lists of the appearance settings and of the appearance window, one
/// source for both: the option that stands for the default theme, the default palette, font and backdrop of each
/// theme and the "(default)" suffix of the choice a theme is drawn with.
/// </summary>
internal static class AppearanceChoices
{
    /// <summary>The value of the first theme's option: choosing it clears the theme.</summary>
    internal const string DefaultTheme = "__lyra_default__";

    internal static LyraThemePreset EffectivePreset(LyraThemePreset? preset) => preset ?? LyraThemePresets.All[0];


    internal static string ThemeName(LyraThemePreset? preset) =>
        preset is null || ReferenceEquals(preset, LyraThemePresets.All[0]) ? DefaultTheme : preset.Name;

    internal static string PaletteName(LyraThemePreset? preset, LyraThemePalette? palette) =>
        (palette ?? LyraThemePresets.DefaultPaletteFor(EffectivePreset(preset))).Name;

    internal static IReadOnlyList<LyraOption<string>> ThemeOptions(string defaultSuffix) =>
        [new(DefaultTheme, $"{LyraThemePresets.All[0].Name} ({defaultSuffix})"),
            .. LyraThemePresets.All.Skip(1).Select(theme => new LyraOption<string>(theme.Name, theme.Name))];

    internal static IReadOnlyList<LyraOption<string>> PaletteOptions(LyraThemePreset? preset, string defaultSuffix)
    {
        var fallback = LyraThemePresets.DefaultPaletteFor(EffectivePreset(preset)).Name;
        return [.. LyraThemePalettes.All.Select(palette => new LyraOption<string>(palette.Name,
            palette.Name == fallback ? $"{palette.Name} ({defaultSuffix})" : palette.Name))];
    }

    /// <summary>
    /// One entry of <paramref name="all"/> drawn at random, never <paramref name="current"/> when the
    /// list holds another: each of the others is as likely as the next.
    /// </summary>
    internal static T RandomOther<T>(IReadOnlyList<T> all, T? current)
        where T : class
    {
        var skipped = -1;
        for (var index = 0; index < all.Count && skipped < 0; index++)
        {
            skipped = ReferenceEquals(all[index], current) ? index : -1;
        }

        if (skipped < 0 || all.Count < 2)
        {
            return all[Random.Shared.Next(all.Count)];
        }

        // One draw among the others: the indexes from the current one on are shifted past it.
        var drawn = Random.Shared.Next(all.Count - 1);
        return all[drawn >= skipped ? drawn + 1 : drawn];
    }

    /// <summary>
    /// The random look of the appearance window and of the application menu: a theme other than the one in
    /// force, and with it a palette and a font other than those in force when their change is bound (any
    /// palette paints any theme, any font sets it). What equals the new theme's own comes back as null, as
    /// when it is picked in the list. The backdrop is drawn too when its change is bound (owner decision of
    /// 2026-11-12): any of those the new theme offers, "None" (the plain page) included, other than the one
    /// in force when the list holds another. The mode, the density, the sizes and the width are never drawn.
    /// </summary>
    internal static async Task RandomLookAsync(
        LyraThemePreset? currentPreset,
        LyraThemePalette? currentPalette,
        LyraThemeFont? currentFont,
        EventCallback<LyraThemePreset?> presetChanged,
        EventCallback<LyraThemePalette?> paletteChanged,
        EventCallback<LyraThemeFont?> fontChanged,
        LyraThemeBackdrop? currentBackdrop = null,
        EventCallback<LyraThemeBackdrop?> backdropChanged = default)
    {
        var theme = RandomOther(LyraThemePresets.All, EffectivePreset(currentPreset));
        var preset = Theme(ThemeName(theme));
        var paletteInForce = PaletteName(currentPreset, currentPalette);
        var fontInForce = FontName(currentPreset, currentFont);
        await presetChanged.InvokeAsync(preset);
        if (paletteChanged.HasDelegate)
        {
            var palette = RandomOther(LyraThemePalettes.All, LyraThemePalettes.All.FirstOrDefault(item => item.Name == paletteInForce));
            await paletteChanged.InvokeAsync(Palette(preset, palette.Name));
        }

        if (fontChanged.HasDelegate)
        {
            var font = RandomOther(LyraThemeFonts.All, LyraThemeFonts.All.FirstOrDefault(item => item.Name == fontInForce));
            await fontChanged.InvokeAsync(Font(preset, font.Name));
        }

        if (backdropChanged.HasDelegate)
        {
            var backdrop = RandomOther(LyraThemePresets.BackdropsFor(preset), EffectiveBackdrop(currentPreset, currentBackdrop));
            await backdropChanged.InvokeAsync(Backdrop(preset, backdrop.Name));
        }
    }

    /// <summary>The theme an option names; null for the default one or an unknown name.</summary>
    internal static LyraThemePreset? Theme(string? name) =>
        name == DefaultTheme ? null : LyraThemePresets.All.FirstOrDefault(theme => theme.Name == name);

    /// <summary>The name of the font a theme is drawn with when <paramref name="font"/> is null.</summary>
    internal static string FontName(LyraThemePreset? preset, LyraThemeFont? font) =>
        (font ?? LyraThemePresets.DefaultFontFor(EffectivePreset(preset))).Name;

    internal static IReadOnlyList<LyraOption<string>> FontOptions(LyraThemePreset? preset, string defaultSuffix)
    {
        var fallback = LyraThemePresets.DefaultFontFor(EffectivePreset(preset)).Name;
        return [.. LyraThemeFonts.All.Select(font => new LyraOption<string>(font.Name,
            font.Name == fallback ? $"{font.Name} ({defaultSuffix})" : font.Name))];
    }

    /// <summary>The font an option names; null for the theme's own font or an unknown name.</summary>
    internal static LyraThemeFont? Font(LyraThemePreset? preset, string? name) =>
        name == LyraThemePresets.DefaultFontFor(EffectivePreset(preset)).Name
            ? null
            : LyraThemeFonts.All.FirstOrDefault(font => font.Name == name);

    /// <summary>
    /// The backdrop a theme is drawn over: <paramref name="backdrop"/> when the theme offers it
    /// (<see cref="LyraThemePresets.BackdropsFor"/>), the one the theme carries otherwise (its own for a theme
    /// of the catalogue, <see cref="LyraThemePreset.Backdrop"/>). Every theme offers every backdrop, so a backdrop is only
    /// dropped when it is not one of the catalogue (a custom backdrop) or the theme is not in it.
    /// </summary>
    internal static LyraThemeBackdrop EffectiveBackdrop(LyraThemePreset? preset, LyraThemeBackdrop? backdrop) =>
        backdrop is not null && LyraThemePresets.BackdropsFor(EffectivePreset(preset)).Contains(backdrop)
            ? backdrop
            : EffectivePreset(preset).Backdrop;

    /// <summary>The theme in force drawn over the backdrop in force, for what it then moves or draws.</summary>
    internal static LyraThemePreset Drawn(LyraThemePreset? preset, LyraThemeBackdrop? backdrop) =>
        backdrop is null ? EffectivePreset(preset) : EffectivePreset(preset).With(EffectiveBackdrop(preset, backdrop));

    /// <summary>Whether the theme moves its colour field over the backdrop in force, so a setting that holds it still has something to hold.</summary>
    internal static bool MovesBackdrop(LyraThemePreset? preset, LyraThemeBackdrop? backdrop) =>
        Drawn(preset, backdrop).Shape.ContainsKey("--lyra-scope-motion");

    /// <summary>The name of the backdrop a theme is drawn over when <paramref name="backdrop"/> is null or not offered.</summary>
    internal static string BackdropName(LyraThemePreset? preset, LyraThemeBackdrop? backdrop) => EffectiveBackdrop(preset, backdrop).Name;

    /// <summary>
    /// The backdrops the theme offers, its own one suffixed as the default; the plain page reads as
    /// <paramref name="noneLabel"/> (a word of the user's language) rather than by its catalogue name.
    /// </summary>
    internal static IReadOnlyList<LyraOption<string>> BackdropOptions(LyraThemePreset? preset, string defaultSuffix, string noneLabel)
    {
        var fallback = LyraThemePresets.DefaultBackdropFor(EffectivePreset(preset));
        return [.. LyraThemePresets.BackdropsFor(EffectivePreset(preset)).Select(backdrop =>
        {
            var label = ReferenceEquals(backdrop, LyraThemeBackdrops.None) ? noneLabel : backdrop.Name;
            return new LyraOption<string>(backdrop.Name, ReferenceEquals(backdrop, fallback) ? $"{label} ({defaultSuffix})" : label);
        })];
    }

    /// <summary>The backdrop an option names; null for the theme's own backdrop or a name the theme does not offer.</summary>
    internal static LyraThemeBackdrop? Backdrop(LyraThemePreset? preset, string? name) =>
        name == LyraThemePresets.DefaultBackdropFor(EffectivePreset(preset)).Name
            ? null
            : LyraThemePresets.BackdropsFor(EffectivePreset(preset)).FirstOrDefault(backdrop => backdrop.Name == name);

    /// <summary>The palette an option names; null for the theme's own palette or an unknown name.</summary>
    internal static LyraThemePalette? Palette(LyraThemePreset? preset, string? name) =>
        name == LyraThemePresets.DefaultPaletteFor(EffectivePreset(preset)).Name
            ? null
            : LyraThemePalettes.All.FirstOrDefault(palette => palette.Name == name);
}

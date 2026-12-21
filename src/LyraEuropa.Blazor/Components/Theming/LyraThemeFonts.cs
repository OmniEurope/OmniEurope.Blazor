
namespace LyraEuropa.Blazor.Components;

/// <summary>
/// The fonts shipped with the library. Each theme is drawn with one of them, and any of them can
/// replace it through <see cref="LyraThemeScope.Font"/>.
/// </summary>
public static class LyraThemeFonts
{
    /// <summary>Every font of the catalogue, the default theme's one first.</summary>
    public static IReadOnlyList<LyraThemeFont> All { get; } =
        [.. FontCatalog.All.Select(font => new LyraThemeFont(font.Name, CatalogDescriptions.Neutral(font.DescriptionKey), font.Family)
        {
            DescriptionKey = font.DescriptionKey,
        })];
}

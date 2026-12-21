
namespace LyraEuropa.Blazor.Components;

/// <summary>
/// The backdrops shipped with the library. Each theme comes with its own (or with none), and any theme
/// but the default one can be drawn over any of them through <see cref="LyraThemeScope.Backdrop"/>.
/// </summary>
public static class LyraThemeBackdrops
{
    /// <summary>No backdrop: the plain page of the theme. The default of Essentiel and of every theme without a backdrop of its own.</summary>
    public static LyraThemeBackdrop None { get; } = new(
        BackdropCatalog.NoneName,
        CatalogDescriptions.Neutral(BackdropCatalog.NoneDescriptionKey),
        new Dictionary<string, string>(StringComparer.Ordinal),
        new Dictionary<string, string>(StringComparer.Ordinal))
    {
        DescriptionKey = BackdropCatalog.NoneDescriptionKey,
    };

    /// <summary>Every backdrop of the catalogue, <see cref="None"/> first.</summary>
    public static IReadOnlyList<LyraThemeBackdrop> All { get; } =
    [
        None,
        .. BackdropCatalog.All.Select(backdrop => new LyraThemeBackdrop(backdrop.Name, CatalogDescriptions.Neutral(backdrop.DescriptionKey), backdrop.Shape, backdrop.DarkShape)
        {
            DescriptionKey = backdrop.DescriptionKey,
        }),
    ];
}

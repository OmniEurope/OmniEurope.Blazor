using LyraEuropa.Blazor.Components;

namespace LyraEuropa.Blazor.Showcase.Examples.Foundations;

/// <summary>The eager and the lazy loading modes side by side.</summary>
public partial class ImageLoadingsExample
{
    private static readonly LyraImageLoading[] Loadings = Enum.GetValues<LyraImageLoading>();

    private static string HintOf(LyraImageLoading loading) => loading == LyraImageLoading.Eager
        ? "Fetched straight away, even out of sight."
        : "Fetched when it nears the visible area. The default.";
}

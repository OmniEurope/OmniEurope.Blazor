
namespace LyraEuropa.Blazor.Components;

/// <summary>
/// The value of <c>data-lyra-density</c> for a component that carries a density of its own: the
/// density's name, or null so the attribute is left out and the component inherits the density of
/// its scope or section.
/// </summary>
internal static class LyraDensityAttribute
{
    internal static string? Of(LyraDensity? density) => density?.ToString().ToLowerInvariant();
}

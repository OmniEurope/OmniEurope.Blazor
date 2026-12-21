namespace LyraEuropa.Blazor.Components;

/// <summary>
/// Rétro's backdrop, the default of the Rétro theme: the rays of a seventies sun, twenty-four wedges of the
/// accent fanning out from a warm disc behind the page and fading before the edges of the window, turning
/// slowly, one turn in two minutes (<c>--lyra-scope-motion</c>), in CSS alone: a repeating conic gradient
/// whose start angle is the scope's turning angle (<c>--lyra-scope-turn</c>), under a veil that fades it
/// into the page and a disc of the warning hue with its halo.
/// </summary>
internal static class RayonsBackdrop
{
    /// <summary>The angle the scope turns once per cycle of a moving field (see the stylesheet, <c>--lyra-scope-turn</c>).</summary>
    private const string Turn = "var(--lyra-scope-turn)";

    /// <summary>The page behind the field: the deeper page a theme asks for, else the palette surface.</summary>
    private const string Page = "var(--lyra-scope-page, var(--lyra-color-surface))";

    /// <summary>The place of the sun, high on the window.</summary>
    private const string Centre = "50% 44%";

    private static readonly string Field = string.Join(", ",
        // The sun: a plateau and its halo.
        $"radial-gradient(circle at {Centre}, var(--lyra-backdrop-sun) 0, var(--lyra-backdrop-sun) 7vmax, transparent 16vmax)",
        // The veil: the rays fade into the page well before the edges.
        $"radial-gradient(circle at {Centre}, transparent 0, transparent 18vmax, {Page} 80vmax)",
        // Twenty-four wedges of 7.5 degrees, a turn per cycle; 360 / 15 is whole, so the turn has no seam.
        $"repeating-conic-gradient(from {Turn} at {Centre}, var(--lyra-backdrop-ray) 0deg 7.5deg, transparent 7.5deg 15deg)");

    public static BackdropDefinition Definition { get; } = new(
        "Rayons",
        "BackdropDescriptionRayons",
        BackdropDefinition.Tokens(
            ("--lyra-backdrop-ray", "color-mix(in srgb, var(--lyra-color-accent-fill) 6%, var(--lyra-color-surface))"),
            ("--lyra-backdrop-sun", "color-mix(in srgb, var(--lyra-color-warning-fill) 14%, var(--lyra-color-surface))"),
            ("--lyra-backdrop", Field),
            ("--lyra-scope-motion", "lyra-scope-turn 120s linear infinite")),
        BackdropDefinition.Tokens(
            ("--lyra-backdrop-ray", "color-mix(in srgb, var(--lyra-color-accent-fill) 10%, var(--lyra-color-surface))"),
            ("--lyra-backdrop-sun", "color-mix(in srgb, var(--lyra-color-warning-fill) 14%, var(--lyra-color-surface))")));
}

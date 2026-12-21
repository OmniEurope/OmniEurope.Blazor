namespace LyraEuropa.Blazor.Components;

/// <summary>
/// How a coloured element such as <see cref="LyraAlert"/> or <see cref="LyraBadge"/> fills its box. The enum
/// has no default of its own: each component states its own (<see cref="LyraAlert"/> draws
/// <see cref="Outline"/>, <see cref="LyraBadge"/> <see cref="Solid"/>, <see cref="LyraStatus"/> and so
/// <see cref="LyraStatusBadge{TValue}"/> <see cref="Tonal"/>), each one chosen for what that component
/// shows.
/// </summary>
public enum LyraFill
{
    /// <summary>A light tint of the colour behind text of the strong shade.</summary>
    Tonal,

    /// <summary>A border of the colour on the surface, no fill.</summary>
    Outline,

    /// <summary>The full colour behind text of the contrasting colour.</summary>
    Solid
}

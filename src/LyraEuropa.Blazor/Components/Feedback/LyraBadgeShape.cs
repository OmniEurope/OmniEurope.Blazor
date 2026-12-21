namespace LyraEuropa.Blazor.Components;

/// <summary>
/// The corners of an <see cref="LyraBadge"/>, whatever its <see cref="LyraFill"/>: the colours, the border
/// and the height do not change, only the radius does (client application acceptance review R-3).
/// </summary>
public enum LyraBadgeShape
{
    /// <summary>Fully rounded ends, like a pill (<c>--lyra-radius-pill</c>). The default.</summary>
    Pill,

    /// <summary>Slightly rounded corners, the small radius of the theme (<c>--lyra-radius-sm</c>), as the badge was drawn before the pill.</summary>
    Rounded,

    /// <summary>Square corners, no radius.</summary>
    Square,
}

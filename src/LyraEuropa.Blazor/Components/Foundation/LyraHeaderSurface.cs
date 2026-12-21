namespace LyraEuropa.Blazor.Components;

/// <summary>
/// What the application header is painted with (<see cref="LyraHeader.Surface"/>). It is a surface,
/// not an <see cref="LyraTone"/>.
/// </summary>
public enum LyraHeaderSurface
{
    /// <summary>The surface colour, the header reading as part of the page.</summary>
    Surface,

    /// <summary>
    /// The theme's accent, with its contrasting text: the header reads as the application's band,
    /// and the ghost buttons, links and sidebar toggle inside it take the band's text colour.
    /// </summary>
    Accent
}

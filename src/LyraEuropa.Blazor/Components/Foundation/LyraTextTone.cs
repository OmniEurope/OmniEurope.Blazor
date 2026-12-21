namespace LyraEuropa.Blazor.Components;

/// <summary>
/// The colour of a text drawn by <see cref="LyraText"/> or <see cref="LyraHeading"/>. It keeps
/// <see cref="Muted"/>, which only a text has, and otherwise speaks the words of <see cref="LyraTone"/>.
/// </summary>
public enum LyraTextTone
{
    /// <summary>The page text colour. The default.</summary>
    Neutral,

    /// <summary>The secondary text colour, for what matters less.</summary>
    Muted,

    /// <summary>The accent colour of the palette.</summary>
    Accent,

    /// <summary>A favourable state.</summary>
    Success,

    /// <summary>An error or a failure.</summary>
    Danger,

    /// <summary>A piece of information, in the information colour of the palette.</summary>
    Info,

    /// <summary>A caution, in the warning colour of the palette.</summary>
    Warning
}

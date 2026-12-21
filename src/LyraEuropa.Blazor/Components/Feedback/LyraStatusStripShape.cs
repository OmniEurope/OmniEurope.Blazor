namespace LyraEuropa.Blazor.Components;

/// <summary>How <see cref="LyraStatusStrip"/> draws each status.</summary>
public enum LyraStatusStripShape
{
    /// <summary>A round point per item, side by side: the last runs of a job.</summary>
    Dot,

    /// <summary>Bars sharing the whole width with no gap: an availability window cut into slices.</summary>
    Segment
}

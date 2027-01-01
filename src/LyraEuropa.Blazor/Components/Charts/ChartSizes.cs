namespace LyraEuropa.Blazor.Components;

/// <summary>
/// The sizes of a chart drawing that its layout, its measured size and its labels all start from. Apart from them,
/// so that none of those types depends on another for a number.
/// </summary>
internal static class ChartSizes
{
    /// <summary>Font size of every chart text, in view-box units (the stylesheet's 3px).</summary>
    internal const double FontSize = 3;

    /// <summary>The smallest size a chart text is drawn at on screen, in CSS pixels, once the drawing is measured.</summary>
    internal const double MinimumTextPixels = 12;

    /// <summary>
    /// The height, in CSS pixels, a measured drawing keeps: a wide chart in a narrow card is drawn less wide than
    /// asked rather than lower than this, so that its text leaves room to its plot.
    /// </summary>
    internal const double MinimumDrawingPixels = 176;
}

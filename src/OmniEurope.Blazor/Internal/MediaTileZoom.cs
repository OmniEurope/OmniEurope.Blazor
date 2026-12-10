namespace OmniEurope.Blazor.Components;

/// <summary>
/// The bounds and the step of the zoom of <see cref="OmniMediaTile"/>, the same as its script's (shared/media-zoom.js):
/// a level is 1 (100 %) to the tile's <see cref="OmniMediaTile.MaxZoom"/>, kept to the hundredth, and a button zooms by a
/// quarter.
/// </summary>
internal static class MediaTileZoom
{
    internal const double Minimum = 1;

    internal const double Step = 1.25;

    /// <summary>The level kept between <see cref="Minimum"/> and <paramref name="maximum"/>, to the hundredth; <see cref="Minimum"/> for a level that is not a number.</summary>
    internal static double Clamp(double level, double maximum) =>
        double.IsFinite(level) ? Math.Round(Math.Clamp(level, Minimum, Math.Max(Minimum, maximum)), 2) : Minimum;

    /// <summary>The level in whole percent (2 is 200).</summary>
    internal static int Percent(double level) => (int)Math.Round(level * 100, MidpointRounding.AwayFromZero);
}

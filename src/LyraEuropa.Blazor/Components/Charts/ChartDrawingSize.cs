namespace LyraEuropa.Blazor.Components;

/// <summary>The size a drawing is shown at, once the page has measured it, and what its text and shape take from it.</summary>
internal sealed class ChartDrawingSize
{
    // The largest text in chart units: a drawing forced very low (MaxHeight) keeps some plot.
    private const double LargestTextSize = 20;

    private double _width;
    private double _maximumHeight;

    /// <summary>Whether the page has measured the drawing: an interactive chart learns its size there.</summary>
    internal bool IsMeasured => _width > 0;

    /// <summary>
    /// Takes the width the page shows the drawing at, and the height ceiling of its stylesheet (0 for none), both in
    /// CSS pixels; false when there is no width or nothing changed.
    /// </summary>
    internal bool Set(double width, double maximumHeight)
    {
        if (width <= 0 || (Math.Abs(width - _width) < 0.5 && Math.Abs(maximumHeight - _maximumHeight) < 0.5))
        {
            return false;
        }

        _width = width;
        _maximumHeight = maximumHeight;
        return true;
    }

    /// <summary>
    /// The width over height to draw: <paramref name="requested"/>, less wide when a measured drawing would otherwise
    /// be lower than <see cref="LyraChartContext.MinimumDrawingPixels"/> (its ceiling, when that is lower still).
    /// </summary>
    internal double AspectRatio(double requested)
    {
        if (!IsMeasured)
        {
            return requested;
        }

        var floor = _maximumHeight > 0 ? Math.Min(LyraChartContext.MinimumDrawingPixels, _maximumHeight) : LyraChartContext.MinimumDrawingPixels;
        return _width / Math.Max(1, requested) < floor ? Math.Max(1, _width / floor) : requested;
    }

    /// <summary>
    /// The size of the text of a drawing <paramref name="viewWidth"/> units wide and 100 high: the drawn
    /// <see cref="LyraChartContext.FontSize"/>, or more when it would show under
    /// <see cref="LyraChartContext.MinimumTextPixels"/>.
    /// </summary>
    internal double TextSize(double viewWidth)
    {
        var perUnit = _width / viewWidth;
        return TextSize(
            LyraChartContext.FontSize,
            LyraChartContext.MinimumTextPixels,
            _maximumHeight > 0 ? Math.Min(perUnit, _maximumHeight / 100) : perUnit,
            LargestTextSize);
    }

    /// <summary>
    /// The size in view box units of a text written <paramref name="drawn"/> units high that must show at
    /// <paramref name="minimumPixels"/> at least, on a drawing showing <paramref name="pixelsPerUnit"/> CSS pixels
    /// per unit; never above <paramref name="largest"/> (nor below <paramref name="drawn"/>, the size kept while
    /// the drawing is not measured).
    /// </summary>
    internal static double TextSize(double drawn, double minimumPixels, double pixelsPerUnit, double largest) =>
        // Rounded up to what an attribute keeps, so the text never lands a hair under the size asked.
        pixelsPerUnit > 0
            ? Math.Clamp(Math.Ceiling(minimumPixels / pixelsPerUnit * 1000) / 1000, drawn, Math.Max(drawn, largest))
            : drawn;
}

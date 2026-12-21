
namespace LyraEuropa.Blazor.Components;

/// <summary>
/// The hover of the lines of an <see cref="LyraChart"/> with <see cref="LyraChart.HighlightOnHover"/>: each
/// line is cut into one transparent zone per point, from halfway to the previous point to halfway to the
/// next one, so anywhere on the line the pointer is in the zone of the nearest point. The stylesheet shows
/// the dot of the zone under the pointer, and the package tooltip shows the text of that point.
/// </summary>
/// <remarks>
/// Drawn after the parts of the chart, so the zones lie over the markers and the pointer finds them on a
/// dot too. No script follows the pointer: the zones and their dot hold without interactivity, with no
/// hover text then. The zones are hidden from assistive technology, for which the chart's data table
/// already lists every value. Written as a render tree so that it stays internal.
/// </remarks>
internal sealed class LyraChartPointHover : ComponentBase
{
    /// <summary>Radius of the dot of the point under the pointer, in drawing units (the drawing is 100 high).</summary>
    internal const double MarkRadius = 2.5;

    /// <summary>The layout of the chart. An object, so every render of the chart redraws the zones.</summary>
    [Parameter, EditorRequired]
    public LyraChartContext Context { get; set; } = default!;

    /// <summary>Draws the group of zones, one per point shown of every line shown.</summary>
    /// <param name="builder">The render tree builder.</param>
    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        var zones = Context.LineSeries.SelectMany(Zones).ToList();
        if (zones.Count == 0)
        {
            return;
        }

        builder.OpenElement(0, "g");
        builder.AddAttribute(1, "class", "lyra-chart__point-hover");
        builder.AddAttribute(2, "aria-hidden", "true");
        foreach (var zone in zones)
        {
            builder.OpenElement(3, "g");
            builder.AddAttribute(4, "class", $"lyra-chart__point-zone {ChartColor.Class(zone.ColorIndex)}");
            builder.AddAttribute(5, "data-lyra-tip", LyraChartContext.Tip(Context, zone.Text));
            if (Context.IsolateLineOnClick)
            {
                builder.AddAttribute(6, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => Context.IsolateSeries(zone.ColorIndex)));
            }

            builder.OpenElement(8, "polyline");
            builder.AddAttribute(9, "class", "lyra-chart__point-reach");
            builder.AddAttribute(10, "points", zone.Reach);
            builder.CloseElement();
            builder.OpenElement(11, "circle");
            builder.AddAttribute(12, "class", "lyra-chart__point-mark");
            builder.AddAttribute(13, "cx", LyraChartGeometry.Number(zone.X));
            builder.AddAttribute(14, "cy", LyraChartGeometry.Number(zone.Y));
            builder.AddAttribute(15, "r", LyraChartGeometry.Number(MarkRadius));
            builder.CloseElement();
            builder.CloseElement();
        }

        builder.CloseElement();
    }

    /// <summary>
    /// The zones of a line, over the points the range shown keeps. The first and last points have one
    /// half only; a point alone repeats itself, so its rounded stroke still draws a place to hover.
    /// </summary>
    private List<Zone> Zones(LyraChartContext.ChartSeriesView series)
    {
        var shown = Enumerable.Range(0, series.Data.Count)
            .Where(Context.InRange)
            .Select(index => (Index: index, Place: Context.ProjectCoordinates(series.Data[index])))
            .Where(point => point.Place.Y > LyraChartContext.OutOfRangeY / 2)
            .ToList();
        var zones = new List<Zone>(shown.Count);
        for (var position = 0; position < shown.Count; position++)
        {
            var (index, place) = shown[position];
            var reach = new List<(double X, double Y)>(3);
            if (position > 0)
            {
                reach.Add(Middle(shown[position - 1].Place, place));
            }

            reach.Add(place);
            if (position < shown.Count - 1)
            {
                reach.Add(Middle(place, shown[position + 1].Place));
            }
            else if (reach.Count == 1)
            {
                reach.Add(place);
            }

            zones.Add(new Zone(place.X, place.Y, series.ColorIndex, Points(reach), Text(series, index)));
        }

        return zones;
    }

    private static (double X, double Y) Middle((double X, double Y) first, (double X, double Y) second) =>
        ((first.X + second.X) / 2, (first.Y + second.Y) / 2);

    private static string Points(IEnumerable<(double X, double Y)> points) =>
        string.Join(' ', points.Select(point => $"{LyraChartGeometry.Number(point.X)},{LyraChartGeometry.Number(point.Y)}"));

    /// <summary>
    /// The text the host gave the point, as it is; else its category and value, after the name of the
    /// series, which the zone hides from the line under it.
    /// </summary>
    private string Text(LyraChartContext.ChartSeriesView series, int index)
    {
        var point = series.Data[index];
        return point.Label ?? (string.IsNullOrWhiteSpace(series.Title)
            ? Context.PointTitle(index, point)
            : LyraChartGeometry.Pair(series.Title, Context.PointTitle(index, point)));
    }

    private sealed class Zone(double x, double y, int colorIndex, string reach, string text)
    {
        public double X { get; } = x;
        public double Y { get; } = y;
        public int ColorIndex { get; } = colorIndex;
        public string Reach { get; } = reach;
        public string Text { get; } = text;
    }
}

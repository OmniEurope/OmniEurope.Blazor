namespace LyraEuropa.Blazor.Components;

/// <summary>
/// The inside labels of a pie: one short text per slice, centred on the middle of its ring (a donut) or at
/// two thirds of the radius of its slice (a disc), kept only when its whole box lies inside the slice, gap
/// included. All in chart units (the drawing is 100 high, centred on 50, 50).
/// </summary>
internal static class PieInsideLabelLayout
{
    // Smallest and largest text, in chart units: the text follows the thickness of the ring, never above 6.
    private const double MaximumFontSize = 6;
    private const double FontShare = 0.34;
    // Where the middle of the text sits on a disc, as a share of its radius.
    private const double DiscShare = 0.62;
    // Clear space kept between the text box and every edge of the slice.
    private const double Margin = 0.5;
    private const double FullCircle = 359.99;

    /// <summary>One label kept: the slice it names, where its middle is, its size and its text.</summary>
    internal sealed class Label(int index, double x, double y, double fontSize, string text)
    {
        public int Index { get; } = index;
        public double X { get; } = x;
        public double Y { get; } = y;
        public double FontSize { get; } = fontSize;
        public string Text { get; } = text;
    }

    /// <summary>
    /// The size of the text for a ring or disc of <paramref name="radius"/>: a share of the thickness of the ring,
    /// never under <paramref name="minimum"/>.
    /// </summary>
    internal static double FontSize(double radius, double minimum = LyraChartContext.FontSize) =>
        Math.Clamp(radius * (1 - LyraChartGeometry.DonutHole) * FontShare, minimum, Math.Max(minimum, MaximumFontSize));

    /// <summary>
    /// The labels that fit: a slice too thin to hold its text, or too small to hold it clear of the gap, has none.
    /// </summary>
    /// <param name="texts">The text of each slice.</param>
    /// <param name="angles">The angles in degrees where each slice starts, then where the last one ends (one more than the texts).</param>
    /// <param name="radius">The outer radius.</param>
    /// <param name="donut">Whether the slices are a ring.</param>
    /// <param name="gap">The gap between slices, in degrees of the rim, as given to the series.</param>
    /// <param name="minimum">The smallest size of the text.</param>
    internal static IReadOnlyList<Label> Place(IReadOnlyList<string> texts, IReadOnlyList<double> angles, double radius, bool donut, double gap, double minimum = LyraChartContext.FontSize)
    {
        var size = FontSize(radius, minimum);
        var inner = donut ? radius * LyraChartGeometry.DonutHole : 0;
        var centre = donut ? (inner + radius) / 2 : radius * DiscShare;
        var kept = new List<Label>();
        for (var index = 0; index < texts.Count; index++)
        {
            if (texts[index].Length == 0)
            {
                continue;
            }

            var middle = (angles[index] + angles[index + 1]) / 2 * Math.PI / 180;
            var x = 50 + (centre * Math.Sin(middle));
            var y = 50 - (centre * Math.Cos(middle));
            var width = ChartTextWidth.Of(texts[index], size) + (2 * Margin);
            var height = size + (2 * Margin);
            if (Holds(x, y, width, height, angles[index], angles[index + 1], radius, inner, donut, gap))
            {
                kept.Add(new Label(index, x, y, size, texts[index]));
            }
        }

        return kept;
    }

    // Whether the box centred on (x, y) lies in the slice: the four corners and the four middles of its sides
    // are in the ring and between the two edges of the slice, each pushed in by the cut of the gap.
    private static bool Holds(double x, double y, double width, double height, double start, double end, double radius, double inner, bool donut, double gap)
    {
        var sweep = end - start;
        var halfWidth = width / 2;
        var halfHeight = height / 2;
        foreach (var (dx, dy) in new[] { (-1, -1), (0, -1), (1, -1), (-1, 0), (1, 0), (-1, 1), (0, 1), (1, 1) })
        {
            var offsetX = x + (dx * halfWidth) - 50;
            var offsetY = y + (dy * halfHeight) - 50;
            var distance = Math.Sqrt((offsetX * offsetX) + (offsetY * offsetY));
            if (distance > radius || distance < inner)
            {
                return false;
            }

            if (sweep >= FullCircle)
            {
                continue;
            }

            // The gap keeps its width across a ring (the cut grows towards the centre), and is a wedge on a disc.
            var cut = Math.Min(donut ? gap / 2 * radius / Math.Max(distance, double.Epsilon) : gap / 2, sweep * LyraChartGeometry.MaxGapShare);
            var angle = (Math.Atan2(offsetX, -offsetY) * 180 / Math.PI) - start;
            angle = ((angle % 360) + 360) % 360;
            if (angle < cut || angle > sweep - cut)
            {
                return false;
            }
        }

        return true;
    }
}

namespace LyraEuropa.Blazor.Components;

/// <summary>The track of a <see cref="LyraArcGauge"/> with its bounds written under both ends; its values take these bounds.</summary>
/// <remarks>
/// A chart part: it derives from <see cref="ComponentBase"/>, not <see cref="LyraComponentBase"/>, on
/// purpose. It draws SVG inside its gauge, so it takes no <c>Id</c>, <c>Class</c> or extra attributes.
/// </remarks>
public partial class LyraArcGaugeScale
{
    /// <summary>The value at the left end of the track.</summary>
    [Parameter] public double Minimum { get; set; }

    /// <summary>The value at the right end of the track.</summary>
    [Parameter] public double Maximum { get; set; } = 100;

    /// <summary>The values drawn on the scale, <see cref="LyraArcGaugeScaleValue"/> components.</summary>
    [Parameter] public RenderFragment? ChildContent { get; set; }

    // The gauge the scale is drawn in, which sizes its text; none when the scale is drawn outside a gauge.
    [CascadingParameter] private LyraArcGauge? Gauge { get; set; }

    private double LimitTextSize => Gauge?.LimitTextSize ?? 5;

    private double LimitBaseline => Gauge?.LimitBaseline ?? 60;

    // Each bound centred under its end of the arc, or anchored to the edge of the drawing when it would cross it.
    private IEnumerable<(double X, string Anchor, string Text)> Limits()
    {
        var (low, high) = (LyraChartGeometry.Display(Minimum), LyraChartGeometry.Display(Maximum));
        yield return TooWide(low) ? (0, "start", low) : (10, "middle", low);
        yield return TooWide(high) ? (100, "end", high) : (90, "middle", high);
    }

    private bool TooWide(string text) => ChartTextWidth.Of(text, LimitTextSize) / 2 > 10;
}

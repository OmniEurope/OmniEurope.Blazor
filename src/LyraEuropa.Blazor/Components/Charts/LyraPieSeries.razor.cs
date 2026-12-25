namespace LyraEuropa.Blazor.Components;

/// <summary>
/// Shares of a whole drawn as the slices of a disc, or of a ring with <see cref="Donut"/>, each in the
/// next colour of the palette. Slices of zero or less are left out.
/// </summary>
/// <remarks>
/// A chart part: it derives from <see cref="ComponentBase"/>, not <see cref="LyraComponentBase"/>, on
/// purpose. It draws SVG inside its chart, so it takes no <c>Id</c>, <c>Class</c> or extra attributes.
/// </remarks>
public partial class LyraPieSeries
{
    private IReadOnlyList<LyraChartSlice> _slices = Array.Empty<LyraChartSlice>();
    private double[] _angles = [0];
    private double _radius = PieLabelLayout.FullRadius;
    private IReadOnlyList<PieLabelLayout.Label> _labels = [];
    private IReadOnlyList<PieInsideLabelLayout.Label> _insideLabels = [];

    [CascadingParameter] private LyraChartContext? ChartContext { get; set; }

    /// <summary>The slices, in the order they are drawn clockwise from the top.</summary>
    [Parameter] public IReadOnlyList<LyraChartSlice> Data { get; set; } = Array.Empty<LyraChartSlice>();

    /// <summary>The name of the series, which the data table of the chart shows above its slices.</summary>
    [Parameter] public string? Title { get; set; }

    /// <summary>
    /// Draws the slices as a ring (a donut) around an empty centre instead of a full disc. Off by default.
    /// </summary>
    [Parameter] public bool Donut { get; set; }

    /// <summary>
    /// Writes beside each slice, outside the disc, its name, with its value or its share of the whole if
    /// asked, joined to the middle of the slice by a leader line. The labels of each side are stacked so
    /// that none overlaps the next, and the disc shrinks to leave them room. Once the drawing is measured, a long
    /// label is broken at its spaces, into three lines at most, and labels that still leave no room for the disc
    /// (a phone) are listed under the drawing; not measured, a label too long is shortened, its hover text whole. <see cref="LyraPieLabels.None"/> by default.
    /// </summary>
    [Parameter] public LyraPieLabels OutsideLabels { get; set; }

    /// <summary>
    /// Writes in each slice, inside the drawing, its name, with its value or its share of the whole if asked:
    /// centred on the ring of a <see cref="Donut"/>, or two thirds of the way out on a disc. The text is
    /// black or white, whichever has the better contrast with the colour of its slice (WCAG AA), and sized to the thickness of
    /// the ring. A slice too thin to hold its text clear of <see cref="SliceGap"/> writes nothing: its name and
    /// value stay in its tooltip, the legend and the data table. Meant for short names (a letter, a grade).
    /// May be combined with <see cref="OutsideLabels"/>. <see cref="LyraPieLabels.None"/> by default.
    /// </summary>
    [Parameter] public LyraPieLabels InsideLabels { get; set; }

    /// <summary>Writes a value, in the tooltip of its slice and for <see cref="LyraPieLabels.NameAndValue"/>; by default the number in the current culture.</summary>
    [Parameter] public Func<double, string>? FormatValue { get; set; }

    /// <summary>
    /// Sets the slices apart, for a chart in pieces: the gap between two slices, in degrees of the rim (2 or 3 for a
    /// clear gap, 30 at most). The gap keeps its width across a ring. 0, the default, draws the slices touching;
    /// a slice too small for the gap keeps a part of its angle, and a single slice stays whole.
    /// </summary>
    [Parameter] public double SliceGap { get; set; }

    private string CssClass => Donut ? "lyra-chart__donut" : "lyra-chart__pie";

    private string ValueText(double value) => FormatValue?.Invoke(value) ?? LyraChartGeometry.Display(value);

    /// <summary>Keeps the slices above zero, computes their angles in proportion to their sum, and registers them with the chart.</summary>
    protected override void OnParametersSet()
    {
        _slices = [.. Data.Where(slice => slice.Value > 0)];
        var total = Math.Max(double.Epsilon, _slices.Sum(slice => slice.Value));
        _angles = new double[_slices.Count + 1];
        for (var index = 0; index < _slices.Count; index++)
        {
            _angles[index + 1] = _angles[index] + (_slices[index].Value / total * 359.999);
        }

        ChartContext?.RegisterPie(this, Title, _slices);
        LayOutLabels(total);
        LayOutInsideLabels(total);
    }

    private void LayOutLabels(double total)
    {
        if (OutsideLabels == LyraPieLabels.None || _slices.Count == 0)
        {
            _radius = PieLabelLayout.FullRadius;
            _labels = [];
            ChartContext?.SetSliceLabels(this, null, namesOnly: false);
            return;
        }

        var texts = _slices.Select(slice => LabelText(slice, OutsideLabels, total)).ToArray();
        var halfWidth = 50 + (ChartContext?.Spread ?? 0);
        var size = ChartContext?.TextSize ?? LyraChartContext.FontSize;
        var middles = Enumerable.Range(0, _slices.Count).Select(index => (_angles[index] + _angles[index + 1]) / 2).ToArray();
        if (ChartContext is { IsMeasured: true } measured)
        {
            // Text large enough to be read is broken into lines to stay beside a disc of a good size. In a card too
            // narrow for that (a phone), the labels are listed under the drawing, whole, and the disc takes its full size.
            var layout = PieLabelLayout.Fit([.. _slices.Select(slice => LabelText(slice, OutsideLabels, total, unbroken: true))], middles, halfWidth, size);
            _radius = layout?.Radius ?? PieLabelLayout.FullRadius;
            _labels = layout?.Labels ?? [];
            measured.SetSliceLabels(this, layout is null ? texts : null, OutsideLabels == LyraPieLabels.Name);
            return;
        }

        ChartContext?.SetSliceLabels(this, null, namesOnly: false);
        _radius = PieLabelLayout.Radius(texts, halfWidth, size);
        _labels = PieLabelLayout.Place(texts, middles, _radius, halfWidth, size);
    }

    private void LayOutInsideLabels(double total)
    {
        if (InsideLabels == LyraPieLabels.None || _slices.Count == 0)
        {
            _insideLabels = [];
            return;
        }

        var texts = _slices.Select(slice => LabelText(slice, InsideLabels, total)).ToArray();
        _insideLabels = PieInsideLabelLayout.Place(texts, _angles, _radius, Donut, EffectiveGap, ChartContext?.TextSize ?? LyraChartContext.FontSize);
    }

    // Unbroken, the spaces of the figure ("43 %", "1 250 €") hold: a label broken into lines never leaves its sign alone.
    private string LabelText(LyraChartSlice slice, LyraPieLabels labels, double total, bool unbroken = false)
    {
        var figure = labels switch
        {
            LyraPieLabels.NameAndValue => ValueText(slice.Value),
            LyraPieLabels.NameAndPercent => (slice.Value / total).ToString("P0", CultureInfo.CurrentCulture),
            _ => null
        };
        return figure is null ? slice.Label : $"{slice.Label} {(unbroken ? figure.Replace(' ', '\u00A0') : figure)}";
    }

    private double EffectiveGap => SliceGap > 0 ? Math.Min(SliceGap, MaxSliceGap) : 0;

    private string SlicePath(int index) =>
        LyraChartGeometry.Arc(_angles[index], _angles[index + 1], _radius, Donut, EffectiveGap);

    private const double MaxSliceGap = 30;

    /// <summary>Removes the series from its chart.</summary>
    public void Dispose()
    {
        ChartContext?.UnregisterPie(this);
        GC.SuppressFinalize(this);
    }
}

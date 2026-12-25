
namespace LyraEuropa.Blazor.Components;

/// <summary>
/// A series of rectangles, one per point, rising from zero to its value: vertical columns by default,
/// horizontal bars with <see cref="Horizontal"/>. Several series stand side by side in each category
/// band, or stack with <see cref="Stacked"/>.
/// </summary>
/// <remarks>
/// A chart part: it derives from <see cref="ComponentBase"/>, not <see cref="LyraComponentBase"/>, on
/// purpose. It draws SVG inside its chart, so it takes no <c>Id</c>, <c>Class</c> or extra attributes.
/// Its point titles are hover texts; the chart's data table is what a screen reader reads.
/// </remarks>
public partial class LyraColumnSeries
{
    [CascadingParameter] private LyraChartContext? ChartContext { get; set; }

    /// <summary>The points: <see cref="LyraChartPoint.X"/> places a point among the categories, <see cref="LyraChartPoint.Y"/> is its value.</summary>
    [Parameter] public IReadOnlyList<LyraChartPoint> Data { get; set; } = Array.Empty<LyraChartPoint>();

    /// <summary>The name of the series, which the legend and the chart's data table show.</summary>
    [Parameter] public string? Title { get; set; }

    /// <summary>Rank in the palette of eight chart colours; a larger index wraps around.</summary>
    [Parameter] public int ColorIndex { get; set; }

    /// <summary>
    /// Stacks the rectangles on the other stacked series of the same direction: all stacked series
    /// share one place in each category band, each value starting where the previous one ended
    /// (positive and negative values stack apart), and the value axis covers the stacked totals. Off
    /// by default: the series takes its own place in the band, beside the other series.
    /// </summary>
    [Parameter] public bool Stacked { get; set; }

    /// <summary>
    /// Draws horizontal bars instead of columns, which turns the whole chart: the values run along the
    /// bottom and the categories down the left. Off by default.
    /// </summary>
    [Parameter] public bool Horizontal { get; set; }

    /// <summary>
    /// Gives each rectangle its own colour of the palette, starting at <see cref="ColorIndex"/> and
    /// following the points, for a single series whose categories are compared with each other (a share
    /// per model). The legend and the data table keep the series colour. Off by default: the whole
    /// series has one colour.
    /// </summary>
    [Parameter] public bool ColorByPoint { get; set; }

    /// <summary>
    /// Says the series is the total of the others, for the tooltip card (<see cref="LyraChart.ShowTooltipCard"/>):
    /// it is then written as the total row, and takes no part in the shares. Several series may be totals: each has its row.
    /// It is drawn as any other. Off by default.
    /// </summary>
    [Parameter] public bool IsTotal { get; set; }

    private string? PointClass(int index) => ColorByPoint ? ChartColor.Class(ColorIndex + index) : null;

    private LyraChartSeriesKind Kind => (Horizontal, Stacked) switch
    {
        (true, true) => LyraChartSeriesKind.StackedBar,
        (true, false) => LyraChartSeriesKind.Bar,
        (false, true) => LyraChartSeriesKind.StackedColumn,
        _ => LyraChartSeriesKind.Column
    };

    /// <summary>Registers the series with its chart, as columns or bars, stacked or not, so the shared plot takes its points into account.</summary>
    protected override void OnParametersSet()
    {
        _domain = null;
        ChartContext?.RegisterSeries(this, Kind, Data, Title, ColorIndex, ColorByPoint, IsTotal);
    }

    // Without a chart around the series, the range of the points is read once per render, not once per rectangle.
    private LyraChartGeometry.ChartDomain? _domain;

    private LyraChartGeometry.ChartDomain Domain => _domain ??= LyraChartGeometry.Domains(Data);

    private (double X, double Y, double Width, double Height) Rectangle(int index) => Horizontal
        ? ChartContext?.BarRect(this, index, Stacked) ?? LyraChartGeometry.BarRect(Data, index, Domain)
        : ChartContext?.ColumnRect(this, index, Stacked) ?? LyraChartGeometry.ColumnRect(Data, index, Domain);

    private string CssClass
    {
        get
        {
            var shape = Horizontal ? "lyra-chart__bars" : "lyra-chart__columns";
            return Stacked ? $"{shape} {shape}--stacked {ChartColor.Class(ColorIndex)}" : $"{shape} {ChartColor.Class(ColorIndex)}";
        }
    }

    /// <summary>Removes the series from its chart.</summary>
    public void Dispose()
    {
        ChartContext?.UnregisterSeries(this);
        GC.SuppressFinalize(this);
    }

    /// <summary>Hidden through a legend entry: the series draws nothing.</summary>
    private bool Hidden => ChartContext?.IsHidden(ColorIndex) == true;
}

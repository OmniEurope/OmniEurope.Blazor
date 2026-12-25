
namespace LyraEuropa.Blazor.Components;

/// <summary>A series drawn as a line through its points.</summary>
/// <remarks>
/// A chart part: it derives from <see cref="ComponentBase"/>, not <see cref="LyraComponentBase"/>, on
/// purpose. It draws SVG inside its chart, so it takes no <c>Id</c>, <c>Class</c> or extra attributes.
/// </remarks>
public partial class LyraLineSeries
{
    [CascadingParameter] private LyraChartContext? ChartContext { get; set; }

    /// <summary>The points: <see cref="LyraChartPoint.X"/> along the categories, <see cref="LyraChartPoint.Y"/> the value.</summary>
    [Parameter] public IReadOnlyList<LyraChartPoint> Data { get; set; } = Array.Empty<LyraChartPoint>();

    /// <summary>The name of the series, which the legend and the data table of the chart show.</summary>
    [Parameter] public string? Title { get; set; }

    /// <summary>Rank in the palette of eight chart colours; a larger index wraps around.</summary>
    [Parameter] public int ColorIndex { get; set; }

    /// <summary>
    /// Draws the line in dashes (<c>lyra-chart__line--dashed</c>), for a target, a forecast or a
    /// series to set apart from the others; the dashes keep their screen size like the stroke. Off by
    /// default: a solid line.
    /// </summary>
    [Parameter] public bool Dashed { get; set; }

    /// <summary>
    /// Says the series is the total of the others, for the tooltip card (<see cref="LyraChart.ShowTooltipCard"/>):
    /// it is then written as the total row, and takes no part in the shares. Several series may be totals: each has its row.
    /// It is drawn as any other. Off by default.
    /// </summary>
    [Parameter] public bool IsTotal { get; set; }

    /// <summary>Registers the series with its chart so the shared plot takes its points into account.</summary>
    protected override void OnParametersSet() => ChartContext?.RegisterSeries(this, LyraChartSeriesKind.Line, Data, Title, ColorIndex, isTotal: IsTotal);

    private string PointText => ChartContext?.Points(this) ?? LyraChartGeometry.Points(Data);

    private string ColorClass => ChartColor.Class(ColorIndex);

    private string CssClass => Dashed ? $"lyra-chart__line lyra-chart__line--dashed {ColorClass}" : $"lyra-chart__line {ColorClass}";

    /// <summary>Removes the series from its chart.</summary>
    public void Dispose()
    {
        ChartContext?.UnregisterSeries(this);
        GC.SuppressFinalize(this);
    }

    /// <summary>Hidden through a legend entry: the series draws nothing.</summary>
    private bool Hidden => ChartContext?.IsHidden(ColorIndex) == true;
}

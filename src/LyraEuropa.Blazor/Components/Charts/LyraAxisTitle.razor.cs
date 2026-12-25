namespace LyraEuropa.Blazor.Components;

/// <summary>The title of an axis: centred below the category labels, or turned upwards left of the value labels.</summary>
/// <remarks>
/// A chart part: it derives from <see cref="ComponentBase"/>, not <see cref="LyraComponentBase"/>, on
/// purpose. It draws SVG inside its chart, so it takes no <c>Id</c>, <c>Class</c> or extra attributes.
/// </remarks>
public partial class LyraAxisTitle : IDisposable
{
    [CascadingParameter] private LyraChartContext? ChartContext { get; set; }

    /// <summary>The title.</summary>
    [Parameter, EditorRequired] public string Text { get; set; } = string.Empty;

    /// <summary>
    /// <see cref="LyraOrientation.Vertical"/> writes the title upwards along the left edge, for a vertical
    /// value axis; <see cref="LyraOrientation.Horizontal"/>, the default, centres it below the plot.
    /// </summary>
    [Parameter] public LyraOrientation Orientation { get; set; } = LyraOrientation.Horizontal;

    private bool Vertical => Orientation == LyraOrientation.Vertical;

    // Below the category labels, or left of the value labels, turned to read upwards.
    // 3 units (more for large text) in from the left edge of the view box, which moves out when the chart is wide.
    private double VerticalX => (ChartContext?.ViewLeft ?? 0) + (ChartContext?.VerticalTitleOffset ?? 3);
    private double X => Vertical ? VerticalX : ((ChartContext?.PlotLeft ?? 14) + PlotRight) / 2;
    private double Y => Vertical ? Middle : Math.Min(98, 100 - ((ChartContext?.TextSize ?? LyraChartContext.FontSize) / 2) - 0.5);
    private double Middle => ((ChartContext?.Top ?? LyraChartContext.PlotTop) + (ChartContext?.Bottom ?? LyraChartContext.PlotBottom)) / 2;
    private double PlotRight => ChartContext?.PlotRight ?? 96;
    private string? Transform => Vertical ? $"rotate(-90 {N(VerticalX)} {N(Middle)})" : null;
    /// <summary>Tells the chart where a title stands, so that its plot leaves it that place.</summary>
    protected override void OnParametersSet() => ChartContext?.RegisterAxisTitle(this, Vertical);

    /// <summary>Gives its place back to the plot.</summary>
    public void Dispose()
    {
        ChartContext?.UnregisterAxisTitle(this);
        GC.SuppressFinalize(this);
    }

    private static string N(double value) => LyraChartGeometry.Number(value);
}

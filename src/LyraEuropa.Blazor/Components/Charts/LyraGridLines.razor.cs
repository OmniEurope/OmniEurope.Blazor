namespace LyraEuropa.Blazor.Components;

/// <summary>Lines across the plot at even intervals of the value axis, the axis itself excepted.</summary>
/// <remarks>
/// A chart part: it derives from <see cref="ComponentBase"/>, not <see cref="LyraComponentBase"/>, on
/// purpose. It draws SVG inside its chart, so it takes no <c>Id</c>, <c>Class</c> or extra attributes.
/// </remarks>
public partial class LyraGridLines
{
    private LyraChartContext? _standalone;
    [CascadingParameter] private LyraChartContext? ChartContext { get; set; }

    /// <summary>Number of intervals; match <see cref="LyraValueAxis.TickCount"/> so each line runs through a graduation.</summary>
    [Parameter] public int Count { get; set; } = 5;

    /// <summary>The chart's layout, or one of its own when the lines are drawn outside a chart.</summary>
    private LyraChartContext Context => ChartContext ?? (_standalone ??= new LyraChartContext());

    /// <summary>Checks the parameters.</summary>
    /// <exception cref="ArgumentOutOfRangeException"><see cref="Count"/> is zero or less.</exception>
    protected override void OnParametersSet()
    {
        if (Count <= 0) throw new ArgumentOutOfRangeException(nameof(Count), "Count must be greater than zero.");
    }

    private static string N(double value) => LyraChartGeometry.Number(value);
}

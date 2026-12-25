namespace LyraEuropa.Blazor.Components;

/// <summary>
/// The axis of categories, with their labels: along the bottom of a vertical chart, down the left of a
/// horizontal one. Label <c>i</c> names the points of index <c>i</c> of every series.
/// </summary>
/// <remarks>
/// A chart part: it derives from <see cref="ComponentBase"/>, not <see cref="LyraComponentBase"/>, on
/// purpose. It draws SVG inside its chart, so it takes no <c>Id</c>, <c>Class</c> or extra attributes.
/// </remarks>
public partial class LyraCategoryAxis
{
    private LyraChartContext? _standalone;
    [CascadingParameter] private LyraChartContext? ChartContext { get; set; }

    /// <summary>The category names, in the order of the points. The data table of the chart lists them all.</summary>
    [Parameter] public IReadOnlyList<string> Labels { get; set; } = Array.Empty<string>();

    /// <summary>The chart's layout, or one of its own when the axis is drawn outside a chart.</summary>
    private LyraChartContext Context => ChartContext ?? (_standalone ??= new LyraChartContext());

    /// <summary>Registers the labels with the chart, or with the axis's own layout outside a chart.</summary>
    protected override void OnParametersSet() => Context.RegisterCategoryAxis(this, Labels);

    // The names written under the plot, centred on their category; measured, the first and the last are anchored
    // inside the drawing when they would leave it, and a neighbour they would meet is left out.
    private IReadOnlyList<(double X, double TextX, string? Anchor, string Text)> Row()
    {
        var labels = Context.VisibleCategoryIndexes(Labels)
            .Select(index => (X: Context.CategoryPosition(index, Labels.Count), Text: Labels[index]))
            .ToArray();
        return Context.IsMeasured
            ? ChartLabelRow.Fit(labels, Context.ViewLeft, Context.ViewLeft + Context.ViewWidth, Context.TextSize, LyraChartContext.LabelGap)
            : [.. labels.Select(label => (label.X, label.X, (string?)"middle", label.Text))];
    }

    private static string N(double value) => LyraChartGeometry.Number(value);

    /// <summary>Removes the axis from its chart.</summary>
    public void Dispose()
    {
        ChartContext?.UnregisterCategoryAxis(this);
        GC.SuppressFinalize(this);
    }
}

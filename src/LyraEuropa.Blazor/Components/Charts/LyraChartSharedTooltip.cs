namespace LyraEuropa.Blazor.Components;

/// <summary>
/// The shared tooltip of a <see cref="LyraChart"/> with <see cref="LyraChart.SharedTooltip"/>: one
/// transparent band per category, across the whole plot, whose SVG title names the category and then
/// the value of every series at that category, one line per series in the order they registered.
/// </summary>
/// <remarks>
/// Drawn after the parts of the chart, so the bands lie over the series and the pointer finds them
/// anywhere in the plot; for the same reason the bands render after the value axis has handed its
/// <c>FormatValue</c> to the layout. Categories are counted by index, like the category axis and the
/// data table: band <c>i</c> covers the points of index <c>i</c> of every series. The bands are
/// hidden from assistive technology, for which the chart's data table already lists every value.
/// With <see cref="Card"/> they show the cards of <see cref="LyraChartTooltipCards"/> instead of a text, and the
/// group of bands is a slider of the keyboard over the categories.
/// Written as a render tree so that it stays internal.
/// </remarks>
internal sealed class LyraChartSharedTooltip : ComponentBase
{
    /// <summary>The layout of the chart. An object, so every render of the chart redraws the bands.</summary>
    [Parameter, EditorRequired]
    public LyraChartContext Context { get; set; } = default!;

    /// <summary>The name of a series in the tooltip: its title, else the chart's "Series 2" fallback.</summary>
    [Parameter, EditorRequired]
    public Func<LyraChartContext.ChartSeriesView, int, string> SeriesName { get; set; } = default!;

    /// <summary>Whether the bands show the card of their category rather than its text.</summary>
    [Parameter]
    public bool Card { get; set; }

    /// <summary>The accessible name of the keyboard's slider over the categories, with <see cref="Card"/>.</summary>
    [Parameter]
    public string? SliderLabel { get; set; }

    /// <summary>Called once the parts of the chart before the bands have registered, at each of their renders.</summary>
    [Parameter]
    public Action? Ready { get; set; }

    /// <summary>Tells the cards to read the chart again.</summary>
    protected override void OnParametersSet() => Ready?.Invoke();

    /// <summary>Draws the group of bands, one per category that holds at least one value.</summary>
    /// <param name="builder">The render tree builder.</param>
    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        var bands = Bands();
        if (bands.Count == 0)
        {
            return;
        }

        builder.OpenElement(0, "g");
        builder.AddAttribute(1, "class", "lyra-chart__hover");
        if (Card)
        {
            builder.AddAttribute(2, "tabindex", "0");
            builder.AddAttribute(3, "role", "slider");
            builder.AddAttribute(4, "aria-label", SliderLabel);
            builder.AddAttribute(5, "aria-orientation", Context.Horizontal ? "vertical" : "horizontal");
            builder.AddAttribute(6, "aria-valuemin", 1);
            builder.AddAttribute(7, "aria-valuemax", bands.Count);
            builder.AddAttribute(8, "aria-valuenow", 1);
            builder.AddAttribute(9, "aria-valuetext", Spoken(bands[0].Text));
        }
        else
        {
            builder.AddAttribute(10, "aria-hidden", "true");
        }

        foreach (var band in bands)
        {
            builder.OpenElement(11, "rect");
            builder.AddAttribute(12, "class", "lyra-chart__hover-band");
            builder.AddAttribute(13, "x", LyraChartGeometry.Number(band.X));
            builder.AddAttribute(14, "y", LyraChartGeometry.Number(band.Y));
            builder.AddAttribute(15, "width", LyraChartGeometry.Number(band.Width));
            builder.AddAttribute(16, "height", LyraChartGeometry.Number(band.Height));
            if (Card)
            {
                builder.AddAttribute(17, "data-lyra-card-index", band.Index);
                builder.AddAttribute(18, "data-lyra-spoken", Spoken(band.Text));
            }
            else
            {
                builder.AddAttribute(19, "data-lyra-tip", band.Text);
            }

            builder.CloseElement();
        }

        builder.CloseElement();
    }

    /// <summary>
    /// The band of each category: from halfway to the previous category to halfway to the next one
    /// (the plot's edge for the first and the last), which is exactly the category band when the
    /// chart has columns or bars. Across the plot on a vertical chart, down it on a horizontal one.
    /// </summary>
    private List<(int Index, double X, double Y, double Width, double Height, string Text)> Bands()
    {
        // A series hidden through the legend is not drawn, so its values leave the hover text too.
        var series = Context.TableSeries.Where(item => !Context.IsHidden(item.ColorIndex)).ToList();
        var (first, last) = Categories(Context, series);
        var count = Math.Max(Context.CategoryLabelCount, series.Select(item => item.Data.Count).DefaultIfEmpty(0).Max());
        var bands = new List<(int, double, double, double, double, string)>(count);
        if (series.Count == 0)
        {
            return bands;
        }

        var horizontal = Context.Horizontal;
        var (start, end) = horizontal
            ? (Context.Top, Context.Bottom)
            : (Context.PlotLeft, Context.PlotRight);
        for (var index = first; index <= last; index++)
        {
            if (Text(series, index) is not { } text)
            {
                continue;
            }

            var from = index == first ? start : Middle(index - 1, index, count);
            var to = index == last ? end : Middle(index, index + 1, count);
            bands.Add(horizontal
                ? (index, Context.PlotLeft, from, Context.PlotRight - Context.PlotLeft, to - from, text)
                : (index, from, Context.Top, to - from, Context.Bottom - Context.Top, text));
        }

        return bands;
    }

    /// <summary>
    /// The first and last categories that may have a band: all of them, or, while a <see cref="LyraRangeNavigator"/>
    /// shows a range, those of the range.
    /// </summary>
    internal static (int First, int Last) Categories(LyraChartContext context, IReadOnlyList<LyraChartContext.ChartSeriesView> series)
    {
        var count = Math.Max(context.CategoryLabelCount, series.Select(item => item.Data.Count).DefaultIfEmpty(0).Max());
        return context.Range is { } range ? (range.First, Math.Min(range.Last, count - 1)) : (0, count - 1);
    }

    /// <summary>The name of category <paramref name="index"/>: its axis label, else the X of the first series that has it.</summary>
    internal static string CategoryName(LyraChartContext context, IReadOnlyList<LyraChartContext.ChartSeriesView> series, int index) =>
        context.CategoryLabel(index)
        ?? LyraChartGeometry.Display(series.First(item => index < item.Data.Count).Data[index].X);

    // The lines of a text as one sentence, for the value text of the slider.
    private static string Spoken(string text) => text.Replace("\n", ", ", StringComparison.Ordinal);

    private double Middle(int first, int second, int count) =>
        (Context.CategoryPosition(first, count) + Context.CategoryPosition(second, count)) / 2;

    /// <summary>
    /// The category on the first line (its axis label, else the X value of the first series that has
    /// the point), then one line per series that has a point there: its name and its value, written
    /// by the value axis's format. Null when no series has a point at that index.
    /// </summary>
    private string? Text(IReadOnlyList<LyraChartContext.ChartSeriesView> series, int index)
    {
        var lines = new List<string>(series.Count + 1);
        for (var column = 0; column < series.Count; column++)
        {
            if (index < series[column].Data.Count)
            {
                lines.Add(LyraChartGeometry.Pair(SeriesName(series[column], column), Context.FormatValue(series[column].Data[index].Y)));
            }
        }

        if (lines.Count == 0)
        {
            return null;
        }

        lines.Insert(0, CategoryName(Context, series, index));
        return string.Join('\n', lines);
    }
}

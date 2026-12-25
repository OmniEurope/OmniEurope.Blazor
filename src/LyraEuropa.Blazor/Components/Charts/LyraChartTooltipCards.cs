namespace LyraEuropa.Blazor.Components;

/// <summary>
/// The cards of the shared tooltip of a <see cref="LyraChart"/> with <see cref="LyraChart.ShowTooltipCard"/>: one per
/// category, written in the page as hidden popovers, of which the chart script shows the one of the category under
/// the pointer, the finger or the keyboard.
/// </summary>
/// <remarks>
/// HTML, so it lives after the drawing; the bands of the shared tooltip, which render after the parts of the chart,
/// ask it to render again (<see cref="Refresh"/>), so the cards read what the parts have just registered. The ring is
/// SVG presentation attributes and every text is rendered by Blazor: nothing needs an inline style or script.
/// Written as a render tree so that it stays internal.
/// </remarks>
internal sealed class LyraChartTooltipCards : ComponentBase
{
    // A circle of circumference 100 in a 36 by 36 box, so a share of 100 is a length along it; the stylesheet strokes
    // it 4 wide, which the box holds whole.
    private const string RingRadius = "15.9155";

    /// <summary>The layout of the chart. An object, so every render of the chart redraws the cards.</summary>
    [Parameter, EditorRequired]
    public LyraChartContext Context { get; set; } = default!;

    /// <summary>The name of a series in the card: its title, else the chart's "Series 2" fallback.</summary>
    [Parameter, EditorRequired]
    public Func<LyraChartContext.ChartSeriesView, int, string> SeriesName { get; set; } = default!;

    /// <summary>Writes a value; by default as the value axis of the chart writes it.</summary>
    [Parameter]
    public Func<double, string>? FormatValue { get; set; }

    /// <summary>Whether the card gives the total, the shares and their ring.</summary>
    [Parameter]
    public bool ShowTotal { get; set; }

    /// <summary>The name of the total row when no series is the total.</summary>
    [Parameter, EditorRequired]
    public string TotalName { get; set; } = string.Empty;

    /// <summary>Renders the cards again, once the parts of the chart have registered what they hold.</summary>
    internal void Refresh() => StateHasChanged();

    /// <summary>Draws one card per category that has a band.</summary>
    /// <param name="builder">The render tree builder.</param>
    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        var series = Context.TableSeries.Where(item => !Context.IsHidden(item.ColorIndex)).ToList();
        if (series.Count == 0)
        {
            return;
        }

        builder.OpenElement(0, "div");
        builder.AddAttribute(1, "class", "lyra-chart__cards");
        var (first, last) = LyraChartSharedTooltip.Categories(Context, series);
        for (var index = first; index <= last; index++)
        {
            var entries = series
                .Select((item, column) => (Item: item, Column: column))
                .Where(entry => index < entry.Item.Data.Count)
                .Select(entry => new ChartTooltipCardModel.Entry(
                    SeriesName(entry.Item, entry.Column),
                    ChartColor.Slot(entry.Item.ColorByPoint ? entry.Item.ColorIndex + index : entry.Item.ColorIndex),
                    entry.Item.Data[index].Y,
                    entry.Item.IsTotal))
                .ToArray();
            if (entries.Length > 0)
            {
                builder.OpenRegion(2);
                Card(builder, index, LyraChartSharedTooltip.CategoryName(Context, series, index), ChartTooltipCardModel.Create(entries, ShowTotal, TotalName));
                builder.CloseRegion();
            }
        }

        builder.CloseElement();
    }

    private void Card(RenderTreeBuilder builder, int index, string title, ChartTooltipCardModel card)
    {
        builder.OpenElement(0, "div");
        builder.SetKey(index);
        builder.AddAttribute(1, "class", "lyra-chart__card");
        builder.AddAttribute(2, "popover", "manual");
        builder.AddAttribute(3, "data-lyra-card", index);
        builder.OpenElement(4, "p");
        builder.AddAttribute(5, "class", "lyra-chart__card-title");
        builder.AddContent(6, title);
        builder.CloseElement();
        builder.OpenElement(7, "div");
        builder.AddAttribute(8, "class", "lyra-chart__card-body");
        if (card.Ring.Count > 0)
        {
            builder.OpenRegion(9);
            Ring(builder, card.Ring);
            builder.CloseRegion();
        }

        builder.OpenElement(10, "table");
        builder.AddAttribute(11, "class", "lyra-chart__card-rows");
        builder.OpenElement(12, "tbody");
        foreach (var row in card.Rows)
        {
            builder.OpenRegion(13);
            Line(builder, row, card);
            builder.CloseRegion();
        }

        builder.CloseElement();
        if (card.Totals.Count > 0)
        {
            builder.OpenElement(14, "tfoot");
            foreach (var total in card.Totals)
            {
                builder.OpenRegion(15);
                Line(builder, total, card);
                builder.CloseRegion();
            }

            builder.CloseElement();
        }

        builder.CloseElement();
        builder.CloseElement();
        builder.CloseElement();
    }

    // One arc per part, each starting where the one before ends, the first at the top.
    private static void Ring(RenderTreeBuilder builder, IReadOnlyList<ChartTooltipCardModel.Row> parts)
    {
        builder.OpenElement(0, "svg");
        builder.AddAttribute(1, "class", "lyra-chart__card-ring");
        builder.AddAttribute(2, "viewBox", "0 0 36 36");
        builder.AddAttribute(3, "aria-hidden", "true");
        builder.AddAttribute(4, "focusable", "false");
        var drawn = 0d;
        foreach (var part in parts)
        {
            var length = part.Share.GetValueOrDefault() * 100;
            builder.OpenElement(5, "circle");
            builder.AddAttribute(6, "class", ChartColor.Class(part.ColorSlot.GetValueOrDefault()));
            builder.AddAttribute(7, "cx", "18");
            builder.AddAttribute(8, "cy", "18");
            builder.AddAttribute(9, "r", RingRadius);
            builder.AddAttribute(10, "stroke-dasharray", $"{LyraChartGeometry.Number(length)} {LyraChartGeometry.Number(100 - length)}");
            builder.AddAttribute(11, "stroke-dashoffset", LyraChartGeometry.Number(25 - drawn));
            builder.CloseElement();
            drawn += length;
        }

        builder.CloseElement();
    }

    // A row: the colour mark and the name, the value, and the share where the card has shares.
    private void Line(RenderTreeBuilder builder, ChartTooltipCardModel.Row row, ChartTooltipCardModel card)
    {
        builder.OpenElement(0, "tr");
        builder.OpenElement(1, "th");
        builder.AddAttribute(2, "scope", "row");
        if (row.ColorSlot is { } slot)
        {
            builder.OpenElement(3, "span");
            builder.AddAttribute(4, "class", $"lyra-chart__swatch {ChartColor.Class(slot)}");
            builder.AddAttribute(5, "aria-hidden", "true");
            builder.CloseElement();
        }

        builder.AddContent(6, row.Name);
        builder.CloseElement();
        builder.OpenElement(7, "td");
        builder.AddContent(8, FormatValue?.Invoke(row.Value) ?? Context.FormatValue(row.Value));
        builder.CloseElement();
        if (card.Rows.Any(part => part.Share is not null))
        {
            builder.OpenElement(9, "td");
            builder.AddAttribute(10, "class", "lyra-chart__card-share");
            builder.AddContent(11, row.Share?.ToString("P0", CultureInfo.CurrentCulture));
            builder.CloseElement();
        }

        builder.CloseElement();
    }
}

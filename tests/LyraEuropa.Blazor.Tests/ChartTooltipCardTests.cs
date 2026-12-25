using System.Globalization;
using Bunit;
using LyraEuropa.Blazor.Components;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;

namespace LyraEuropa.Blazor.Tests;

/// <summary>
/// The shared tooltip as a card (<see cref="LyraChart.ShowTooltipCard"/>): what each category's card says, and that
/// a chart without it keeps the text tooltip it had.
/// </summary>
public sealed class ChartTooltipCardTests : LyraBunitContext
{
    private static readonly IReadOnlyList<string> Months = ["January", "February"];

    [Fact]
    public void WithoutTheCard_TheSharedTooltipStaysAText()
    {
        var chart = RenderColumns(card: false);

        Assert.Empty(chart.FindAll(".lyra-chart__card"));
        Assert.Equal("true", chart.Find(".lyra-chart__hover").GetAttribute("aria-hidden"));
        Assert.All(chart.FindAll(".lyra-chart__hover-band"), band => Assert.NotNull(band.GetAttribute("data-lyra-tip")));
        Assert.Equal("img", chart.Find("svg.lyra-chart__svg").GetAttribute("role"));
    }

    [Fact]
    public void TheCard_HasOneHiddenPopoverPerCategory_WithARowPerSeries_TheTotalAndTheShares()
    {
        var chart = RenderColumns(card: true);

        var cards = chart.FindAll(".lyra-chart__card");
        Assert.Equal(2, cards.Count);
        Assert.All(cards, card => Assert.Equal("manual", card.GetAttribute("popover")));
        Assert.Equal("January", cards[0].QuerySelector(".lyra-chart__card-title")!.TextContent);
        var rows = cards[0].QuerySelectorAll("tbody tr");
        Assert.Equal(["Rent", "Food"], rows.Select(row => row.QuerySelector("th")!.TextContent.Trim()));
        Assert.Equal(["€750", "€250"], rows.Select(row => row.QuerySelector("td")!.TextContent));
        Assert.Equal([0.75.ToString("P0", CultureInfo.CurrentCulture), 0.25.ToString("P0", CultureInfo.CurrentCulture)],
            rows.Select(row => row.QuerySelector(".lyra-chart__card-share")!.TextContent));
        Assert.Equal("Total", cards[0].QuerySelector("tfoot th")!.TextContent.Trim());
        Assert.Equal("€1000", cards[0].QuerySelector("tfoot td")!.TextContent);
        // The colour mark of each row is its series'.
        Assert.Equal(["lyra-chart__swatch lyra-chart-color-0", "lyra-chart__swatch lyra-chart-color-3"],
            rows.Select(row => row.QuerySelector("th span")!.GetAttribute("class")));
        // A ring of two arcs, from the top, that close the circle.
        var arcs = cards[0].QuerySelectorAll(".lyra-chart__card-ring circle");
        Assert.Equal(["75 25", "25 75"], arcs.Select(arc => arc.GetAttribute("stroke-dasharray")));
        Assert.Equal(["25", "-50"], arcs.Select(arc => arc.GetAttribute("stroke-dashoffset")));
    }

    [Fact]
    public void TheCard_BandsNameTheirCard_AndAreASliderOfTheKeyboard()
    {
        var chart = RenderColumns(card: true);

        Assert.Equal("group", chart.Find("svg.lyra-chart__svg").GetAttribute("role"));
        var group = chart.Find(".lyra-chart__hover");
        Assert.Equal("slider", group.GetAttribute("role"));
        Assert.Equal("0", group.GetAttribute("tabindex"));
        Assert.False(group.HasAttribute("aria-hidden"));
        Assert.Equal("1", group.GetAttribute("aria-valuemin"));
        Assert.Equal("2", group.GetAttribute("aria-valuemax"));
        Assert.Equal("horizontal", group.GetAttribute("aria-orientation"));
        Assert.False(string.IsNullOrWhiteSpace(group.GetAttribute("aria-label")));
        Assert.Contains("January", group.GetAttribute("aria-valuetext"), StringComparison.Ordinal);
        var bands = chart.FindAll(".lyra-chart__hover-band");
        Assert.Equal(["0", "1"], bands.Select(band => band.GetAttribute("data-lyra-card-index")));
        Assert.All(bands, band => Assert.Null(band.GetAttribute("data-lyra-tip")));
        // The points of a line keep no hover of their own under the bands.
        Assert.Empty(chart.FindAll(".lyra-chart__point-zone"));
    }

    [Fact]
    public void FormatTooltipValue_WritesTheValuesOfTheCard()
    {
        var chart = RenderColumns(card: true, format: value => $"{value:0} EUR");

        Assert.Equal("750 EUR", chart.Find(".lyra-chart__card tbody td").TextContent);
        Assert.Equal("1000 EUR", chart.Find(".lyra-chart__card tfoot td").TextContent);
    }

    [Fact]
    public void ASeriesDeclaredTheTotal_IsTheTotalRow_AndNoPartOfTheShares()
    {
        var chart = Render<LyraChart>(parameters => parameters
            .Add(component => component.Label, "Costs")
            .Add(component => component.ShowTooltipCard, true)
            .AddChildContent(builder =>
            {
                Column(builder, 0, "Supplies", 0, 30);
                Column(builder, 10, "Energy", 1, 70);
                Total(builder, 20, "All costs", 4, 100);
            }));

        var card = chart.Find(".lyra-chart__card");
        Assert.Equal(2, card.QuerySelectorAll("tbody tr").Length);
        Assert.Equal("All costs", card.QuerySelector("tfoot th")!.TextContent.Trim());
        Assert.Equal(["30 70", "70 30"], card.QuerySelectorAll("circle").Select(arc => arc.GetAttribute("stroke-dasharray")));
    }

    [Fact]
    public void TwoSeriesDeclaredTotals_HaveARowEach_AndNoPartOfTheShares()
    {
        var chart = Render<LyraChart>(parameters => parameters
            .Add(component => component.Label, "Costs")
            .Add(component => component.ShowTooltipCard, true)
            .AddChildContent(builder =>
            {
                Column(builder, 0, "Supplies", 0, 30);
                Column(builder, 10, "Energy", 1, 70);
                Total(builder, 20, "This year", 4, 100);
                Total(builder, 30, "Last year", 5, 90);
            }));

        var card = chart.Find(".lyra-chart__card");
        Assert.Equal(["Supplies", "Energy"], card.QuerySelectorAll("tbody th").Select(name => name.TextContent.Trim()));
        Assert.Equal(["This year", "Last year"], card.QuerySelectorAll("tfoot th").Select(name => name.TextContent.Trim()));
        Assert.Equal(["100", "90"], card.QuerySelectorAll("tfoot tr").Select(row => row.QuerySelector("td")!.TextContent));
        Assert.Equal(["lyra-chart__swatch lyra-chart-color-4", "lyra-chart__swatch lyra-chart-color-5"],
            card.QuerySelectorAll("tfoot th span").Select(mark => mark.GetAttribute("class")));
        Assert.Equal(["30 70", "70 30"], card.QuerySelectorAll("circle").Select(arc => arc.GetAttribute("stroke-dasharray")));
    }

    [Fact]
    public void ANegativeValue_LeavesTheTotal_WithoutSharesNorRing()
    {
        var card = ChartTooltipCardModel.Create([new("In", 0, 10, false), new("Out", 1, -4, false)], showTotal: true, "Total");

        Assert.All(card.Rows, row => Assert.Null(row.Share));
        Assert.Empty(card.Ring);
        Assert.Equal(6, Assert.Single(card.Totals).Value);
    }

    [Fact]
    public void OneSeries_HasNeitherTotalNorRing_AndOnePositivePartHasNoRing()
    {
        var one = ChartTooltipCardModel.Create([new("Rent", 0, 10, false)], showTotal: true, "Total");
        Assert.Empty(one.Totals);
        Assert.Null(one.Rows[0].Share);
        Assert.Empty(one.Ring);

        var half = ChartTooltipCardModel.Create([new("Rent", 0, 10, false), new("Food", 1, 0, false)], showTotal: true, "Total");
        Assert.Equal(1, half.Rows[0].Share);
        Assert.Empty(half.Ring);
    }

    [Fact]
    public void ShowTooltipTotalOff_EverySeriesIsAPlainRow()
    {
        var chart = RenderColumns(card: true, showTotal: false);

        var card = chart.Find(".lyra-chart__card");
        Assert.Equal(2, card.QuerySelectorAll("tbody tr").Length);
        Assert.Null(card.QuerySelector("tfoot"));
        Assert.Null(card.QuerySelector("svg"));
        Assert.Null(card.QuerySelector(".lyra-chart__card-share"));
    }

    [Fact]
    public void TheCards_FollowValuesThatChange()
    {
        var chart = RenderColumns(card: true);

        chart.Render(parameters => parameters.AddChildContent(builder => Columns(builder, [new(0, 100), new(1, 1)], [new(0, 300), new(1, 1)])));

        chart.WaitForAssertion(() => Assert.Equal("€400", chart.Find(".lyra-chart__card tfoot td").TextContent));
    }

    private IRenderedComponent<LyraChart> RenderColumns(bool card, Func<double, string>? format = null, bool showTotal = true) =>
        Render<LyraChart>(parameters => parameters
            .Add(component => component.Label, "Spending")
            .Add(component => component.SharedTooltip, true)
            .Add(component => component.ShowTooltipCard, card)
            .Add(component => component.ShowTooltipTotal, showTotal)
            .Add(component => component.FormatTooltipValue, format)
            .AddChildContent(builder => Columns(builder, [new(0, 750), new(1, 600)], [new(0, 250), new(1, 400)])));

    private static void Columns(RenderTreeBuilder builder, IReadOnlyList<LyraChartPoint> rent, IReadOnlyList<LyraChartPoint> food)
    {
        builder.OpenComponent<LyraCategoryAxis>(0);
        builder.AddAttribute(1, nameof(LyraCategoryAxis.Labels), Months);
        builder.CloseComponent();
        builder.OpenComponent<LyraValueAxis>(2);
        builder.AddAttribute(3, nameof(LyraValueAxis.Automatic), true);
        builder.AddAttribute(4, nameof(LyraValueAxis.FormatValue), (Func<double, string>)Euro);
        builder.CloseComponent();
        builder.OpenComponent<LyraColumnSeries>(5);
        builder.AddAttribute(6, nameof(LyraColumnSeries.Title), "Rent");
        builder.AddAttribute(7, nameof(LyraColumnSeries.Data), rent);
        builder.CloseComponent();
        builder.OpenComponent<LyraColumnSeries>(8);
        builder.AddAttribute(9, nameof(LyraColumnSeries.Title), "Food");
        builder.AddAttribute(10, nameof(LyraColumnSeries.ColorIndex), 3);
        builder.AddAttribute(11, nameof(LyraColumnSeries.Data), food);
        builder.CloseComponent();
    }

    private static void Column(RenderTreeBuilder builder, int sequence, string title, int color, double value)
    {
        builder.OpenComponent<LyraColumnSeries>(sequence);
        builder.AddAttribute(sequence + 1, nameof(LyraColumnSeries.Title), title);
        builder.AddAttribute(sequence + 2, nameof(LyraColumnSeries.ColorIndex), color);
        builder.AddAttribute(sequence + 3, nameof(LyraColumnSeries.Data), (IReadOnlyList<LyraChartPoint>)[new(0, value)]);
        builder.CloseComponent();
    }

    private static void Total(RenderTreeBuilder builder, int sequence, string title, int color, double value)
    {
        builder.OpenComponent<LyraLineSeries>(sequence);
        builder.AddAttribute(sequence + 1, nameof(LyraLineSeries.Title), title);
        builder.AddAttribute(sequence + 2, nameof(LyraLineSeries.IsTotal), true);
        builder.AddAttribute(sequence + 3, nameof(LyraLineSeries.ColorIndex), color);
        builder.AddAttribute(sequence + 4, nameof(LyraLineSeries.Data), (IReadOnlyList<LyraChartPoint>)[new(0, value)]);
        builder.CloseComponent();
    }

    private static string Euro(double value) => string.Create(CultureInfo.InvariantCulture, $"€{value:0}");

    [Fact]
    public void TheCard_TurnedOnAfterTheFirstRender_IsDrawnAndFollowsItsChart()
    {
        var chart = RenderColumns(card: false);

        chart.Render(parameters => parameters.Add(component => component.ShowTooltipCard, true));

        chart.WaitForAssertion(() => Assert.Equal(2, chart.FindAll(".lyra-chart__card").Count));
        chart.Render(parameters => parameters.AddChildContent(builder => Columns(builder, [new(0, 100), new(1, 1)], [new(0, 300), new(1, 1)])));
        chart.WaitForAssertion(() => Assert.Equal("€400", chart.Find(".lyra-chart__card tfoot td").TextContent));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void TheCard_TurnedOnInTheRenderBatchThatDrewTheChartWithoutIt_IsDrawnAndFollowsItsChart(bool shownBefore)
    {
        // A part of the host after the chart turns the card on while the drawing of the chart still waits for its turn:
        // the bands then render for a card that is not there yet, or for one that has just been removed.
        var host = Render<LateCardHost>(parameters => parameters.Add(component => component.ShownBefore, shownBefore));
        if (shownBefore)
        {
            Assert.Equal(2, host.FindAll(".lyra-chart__card").Count);
            host.Render(parameters => parameters.Add(component => component.TurnOffThenOn, true));
        }

        host.WaitForAssertion(() => Assert.Equal(2, host.FindAll(".lyra-chart__card").Count));
        Assert.Equal(["January", "February"], host.FindAll(".lyra-chart__card-title").Select(title => title.TextContent));
        Assert.Equal(["€1000", "€1000"], host.FindAll(".lyra-chart__card tfoot tr").Select(total => total.QuerySelector("td")!.TextContent));
        // Each band names the card it shows, on the slider of the keyboard.
        Assert.Equal("slider", host.Find(".lyra-chart__hover").GetAttribute("role"));
        Assert.Equal(
            host.FindAll(".lyra-chart__card").Select(card => card.GetAttribute("data-lyra-card")),
            host.FindAll(".lyra-chart__hover-band").Select(band => band.GetAttribute("data-lyra-card-index")));

        host.Render(parameters => parameters.Add(component => component.Rent, 150));

        host.WaitForAssertion(() => Assert.Equal("€400", host.Find(".lyra-chart__card tfoot td").TextContent));
    }

    /// <summary>A host whose part after the chart turns the tooltip card on in the render batch that draws the chart without it.</summary>
    private sealed class LateCardHost : ComponentBase
    {
        private bool _card;

        [Parameter] public bool ShownBefore { get; set; }

        [Parameter] public bool TurnOffThenOn { get; set; }

        [Parameter] public double Rent { get; set; } = 750;

        protected override void OnInitialized() => _card = ShownBefore;

        protected override void OnParametersSet()
        {
            if (TurnOffThenOn)
            {
                _card = false;
            }
        }

        protected override void BuildRenderTree(RenderTreeBuilder builder)
        {
            builder.OpenComponent<LyraChart>(0);
            builder.AddAttribute(1, nameof(LyraChart.Label), "Spending");
            builder.AddAttribute(2, nameof(LyraChart.ShowTooltipCard), _card);
            builder.AddAttribute(3, nameof(LyraChart.ChildContent), (RenderFragment)(inner =>
                Columns(inner, [new(0, Rent), new(1, 600)], [new(0, 250), new(1, 400)])));
            builder.CloseComponent();
            if (!_card)
            {
                builder.OpenComponent<CardSwitch>(4);
                builder.AddAttribute(5, nameof(CardSwitch.TurnOn), (Action)(() =>
                {
                    _card = true;
                    StateHasChanged();
                }));
                builder.CloseComponent();
            }
        }
    }

    private sealed class CardSwitch : ComponentBase
    {
        [Parameter] public Action TurnOn { get; set; } = default!;

        protected override void OnInitialized() => TurnOn();
    }

    [Fact]
    public void TheSliderOfHorizontalBars_RunsFromTopToBottom()
    {
        var chart = Render<LyraChart>(parameters => parameters
            .Add(component => component.Label, "Teams")
            .Add(component => component.ShowTooltipCard, true)
            .AddChildContent<LyraColumnSeries>(series => series
                .Add(column => column.Horizontal, true)
                .Add(column => column.Data, [new LyraChartPoint(0, 3), new LyraChartPoint(1, 5)])));

        Assert.Equal("vertical", chart.Find(".lyra-chart__hover").GetAttribute("aria-orientation"));
    }

    [Fact]
    public void ACategoryWithoutAValue_AndAChartWithoutASeries_HaveNoCard()
    {
        var chart = Render<LyraChart>(parameters => parameters
            .Add(component => component.Label, "Spending")
            .Add(component => component.ShowTooltipCard, true)
            .AddChildContent(builder =>
            {
                builder.OpenComponent<LyraCategoryAxis>(0);
                builder.AddAttribute(1, nameof(LyraCategoryAxis.Labels), (IReadOnlyList<string>)["January", "February", "March"]);
                builder.CloseComponent();
                Column(builder, 2, "Rent", 0, 750);
            }));
        Assert.Equal("January", Assert.Single(chart.FindAll(".lyra-chart__card-title")).TextContent);

        var bare = Render<LyraChart>(parameters => parameters
            .Add(component => component.Label, "Nothing")
            .Add(component => component.ShowTooltipCard, true)
            .AddChildContent<LyraCategoryAxis>(axis => axis.Add(categories => categories.Labels, Months)));
        Assert.Empty(bare.FindAll(".lyra-chart__cards"));
    }
}

using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using LyraEuropa.Blazor.Components;
using static LyraEuropa.Blazor.Tests.ChartRenderTreeHelpers;

namespace LyraEuropa.Blazor.Tests;

/// <summary>
/// The chart parts in the shapes their suites leave out: an axis title, a category axis, a legend and
/// markers drawn outside a chart, grid lines and data labels of horizontal bars, a gauge scale without
/// room, a value axis whose bounds are reversed, and a shared hover text over series of unequal length.
/// </summary>
public sealed class ChartComponentEdgeTests : LyraBunitContext
{
    [Fact]
    public void AxisTitle_OutsideAChart_SitsOnTheDefaultPlot()
    {
        var below = Render<LyraAxisTitle>(parameters => parameters.Add(component => component.Text, "Mois"));
        var upwards = Render<LyraAxisTitle>(parameters => parameters.Add(component => component.Text, "Euros").Add(component => component.Orientation, LyraOrientation.Vertical));

        Assert.Equal("55", below.Find("text").GetAttribute("x"));
        Assert.Equal("3", upwards.Find("text").GetAttribute("x"));
        Assert.Equal("rotate(-90 3 45)", upwards.Find("text").GetAttribute("transform"));
    }

    [Fact]
    public void CategoryAxis_OutsideAChart_KeepsItsOwnLayoutAcrossRenders_AndLeavesNothingOnDisposal()
    {
        var axis = Render<LyraCategoryAxis>(parameters => parameters.Add(component => component.Labels, ["janv.", "févr."]));
        axis.Render(parameters => parameters.Add(component => component.Labels, ["janv.", "févr.", "mars"]));

        Assert.Contains("mars", axis.Markup, StringComparison.Ordinal);
        axis.Instance.Dispose();
    }

    [Fact]
    public void Legend_OutsideAChart_TakesTheDefaultColumn()
    {
        var legend = Render<LyraLegend>(parameters => parameters
            .Add(component => component.Items, ["Ventes"])
            .Add(component => component.Placement, LyraLegendPlacement.Right));

        Assert.Contains("Ventes", legend.Markup, StringComparison.Ordinal);
        Assert.Contains("x=\"79", legend.Markup, StringComparison.Ordinal);
    }

    [Fact]
    public void Markers_OutsideAChart_TitleEachPointByItsLabelOrItsValue()
    {
        var markers = Render<LyraMarkers>(parameters => parameters.Add(component => component.Data, [new LyraChartPoint(0, 4, "Lundi"), new LyraChartPoint(1, 7)]));
        var columns = Render<LyraColumnSeries>(parameters => parameters.Add(component => component.Data, [new LyraChartPoint(0, 4, "Lundi"), new LyraChartPoint(1, 7)]));

        Assert.Equal(["Lundi", "7"], markers.FindAll("[data-lyra-tip]").Select(title => title.GetAttribute("data-lyra-tip")!));
        Assert.Equal(["Lundi", "7"], columns.FindAll("[data-lyra-tip]").Select(title => title.GetAttribute("data-lyra-tip")!));
    }

    [Fact]
    public void HorizontalBars_DrawVerticalGridLines_AndTheirLabelsPastTheBarEnds()
    {
        var chart = Render<LyraChart>(parameters => parameters
            .Add(component => component.Label, "Barres")
            .AddChildContent(builder =>
            {
                Child<LyraGridLines>(builder, 0, ("Count", 4));
                Child<LyraColumnSeries>(builder, 10, ("Data", Points(3, 5)), ("Horizontal", true), ("Title", "Ventes"));
                Child<LyraSeriesDataLabels>(builder, 20, ("Data", new[] { new LyraChartPoint(0, 3, "trois"), new LyraChartPoint(1, 5) }), ("FormatValue", (Func<double, string>)(value => $"{value} €")));
            }));

        chart.WaitForAssertion(() =>
        {
            var lines = chart.FindAll(".lyra-chart__grid-lines line");
            Assert.Equal(4, lines.Count);
            Assert.All(lines, line => Assert.Equal(line.GetAttribute("x1"), line.GetAttribute("x2")));
            var labels = chart.FindAll(".lyra-chart__labels text");
            Assert.Equal(["trois", "5 €"], labels.Select(label => label.TextContent));
            Assert.All(labels, label => Assert.Equal("central", label.GetAttribute("dominant-baseline")));
        });
    }

    [Fact]
    public void ColorByPoint_PaintsEachBar_AndInsideLabelsStartAtTheBarStart()
    {
        var data = new[] { new LyraChartPoint(0, 80, "Opus · 80%"), new LyraChartPoint(1, 20, "Sonnet · 20%") };
        var chart = Render<LyraChart>(parameters => parameters
            .Add(component => component.Label, "Modèles")
            .AddChildContent(builder =>
            {
                Child<LyraColumnSeries>(builder, 0, ("Data", data), ("Horizontal", true), ("ColorByPoint", true), ("ColorIndex", 2));
                Child<LyraSeriesDataLabels>(builder, 10, ("Data", data), ("Inside", true), ("InsideContrast", false));
            }));

        chart.WaitForAssertion(() =>
        {
            var bars = chart.FindAll(".lyra-chart__bars rect");
            Assert.Equal(["lyra-chart-color-2", "lyra-chart-color-3"], bars.Select(bar => bar.GetAttribute("class")));
            Assert.NotNull(chart.Find(".lyra-chart__labels.lyra-chart__labels--inside"));
            var labels = chart.FindAll(".lyra-chart__labels text");
            Assert.Equal(["Opus · 80%", "Sonnet · 20%"], labels.Select(label => label.TextContent));
            // Both labels begin at the start of the bars, whatever their length.
            var barStart = double.Parse(bars[0].GetAttribute("x")!, System.Globalization.CultureInfo.InvariantCulture);
            Assert.All(labels, label => Assert.Equal(barStart + 1.5, double.Parse(label.GetAttribute("x")!, System.Globalization.CultureInfo.InvariantCulture), 3));
        });
    }

    [Fact]
    public void ColumnSeries_WithoutColorByPoint_LeavesItsBarsWithoutClass()
    {
        var chart = Render<LyraChart>(parameters => parameters
            .Add(component => component.Label, "Ventes")
            .AddChildContent(builder => Child<LyraColumnSeries>(builder, 0, ("Data", Points(3, 5)))));

        chart.WaitForAssertion(() => Assert.All(chart.FindAll(".lyra-chart__columns rect"), bar => Assert.False(bar.HasAttribute("class"))));
    }

    [Fact]
    public void GaugeScaleWithoutRoom_DrawsItsValueAtTheMinimum()
    {
        var gauge = Render<LyraArcGauge>(parameters => parameters
            .Add(component => component.Label, "Charge")
            .AddChildContent(builder =>
            {
                builder.OpenComponent<LyraArcGaugeScale>(0);
                builder.AddComponentParameter(1, nameof(LyraArcGaugeScale.Minimum), 10d);
                builder.AddComponentParameter(2, nameof(LyraArcGaugeScale.Maximum), 10d);
                builder.AddComponentParameter(3, nameof(LyraArcGaugeScale.ChildContent), (RenderFragment)(inner => Child<LyraArcGaugeScaleValue>(inner, 0, ("Value", 50d))));
                builder.CloseComponent();
            }));

        Assert.Contains(">10<", gauge.Markup, StringComparison.Ordinal);
    }

    [Fact]
    public void ValueAxis_WhoseMaximumDoesNotExceedItsMinimum_IsRefused() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => Render<LyraValueAxis>(parameters => parameters
            .Add(component => component.Minimum, 10d)
            .Add(component => component.Maximum, 10d)));

    [Fact]
    public void SharedTooltip_OverSeriesOfUnequalLength_NamesOnlyTheSeriesThatHaveThePoint_AndSkipsEmptyCategories()
    {
        var chart = Render<LyraChart>(parameters => parameters
            .Add(component => component.Label, "Audience")
            .Add(component => component.SharedTooltip, true)
            .AddChildContent(builder =>
            {
                Child<LyraCategoryAxis>(builder, 0, ("Labels", new[] { "janv.", "févr.", "mars", "avril" }));
                Child<LyraLineSeries>(builder, 10, ("Data", Points(1, 2, 3)), ("Title", "Visites"));
                Child<LyraLineSeries>(builder, 20, ("Data", Points(4)), ("Title", "Achats"));
            }));

        chart.WaitForAssertion(() =>
        {
            var bands = chart.FindAll(".lyra-chart__hover-band").Select(title => title.GetAttribute("data-lyra-tip")!).ToArray();
            // Avril has no point in any series: no band.
            Assert.Equal(3, bands.Length);
            Assert.Contains("Achats", bands[0], StringComparison.Ordinal);
            Assert.DoesNotContain("Achats", bands[1], StringComparison.Ordinal);
        });
    }

    [Fact]
    public void GridLines_OutsideAChart_KeepTheirOwnLayoutAcrossRenders()
    {
        var lines = Render<LyraGridLines>(parameters => parameters.Add(component => component.Count, 2));
        lines.Render(parameters => parameters.Add(component => component.Count, 3));

        Assert.Equal(3, lines.FindAll("line").Count);
        Assert.All(lines.FindAll("line"), line => Assert.Equal(line.GetAttribute("y1"), line.GetAttribute("y2")));
    }

    [Fact]
    public void Gauge_ForgettingAValueItNeverHad_ChangesNothing()
    {
        var gauge = Render<LyraArcGauge>(parameters => parameters.Add(component => component.Label, "Charge"));
        var renders = gauge.RenderCount;

        gauge.Instance.RemoveValue(new object());

        Assert.Equal(renders, gauge.RenderCount);
    }

    [Fact]
    public void Geometry_OfNoPoint_IsEmpty()
    {
        Assert.Equal(string.Empty, LyraChartGeometry.Points([]));
        Assert.Equal(string.Empty, LyraChartGeometry.AreaPoints([]));
    }
}

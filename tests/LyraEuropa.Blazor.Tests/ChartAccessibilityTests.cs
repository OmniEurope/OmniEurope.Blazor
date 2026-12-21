using System.Globalization;
using Bunit;
using Microsoft.AspNetCore.Components;
using LyraEuropa.Blazor.Components;
using static LyraEuropa.Blazor.Tests.ChartRenderTreeHelpers;

namespace LyraEuropa.Blazor.Tests;

/// <summary>
/// What a screen reader gets from a chart and a gauge, the numbers written in the current culture, one
/// series component for columns and bars, and a legend read from the series.
/// </summary>
public sealed class ChartAccessibilityTests : LyraBunitContext
{
    private static readonly IReadOnlyList<string> Quarters = ["T1", "T2"];

    [Fact]
    public void Gauge_AccessibleName_CarriesItsValue_EvenWhenTheValueIsNotWritten()
    {
        var gauge = Render<LyraArcGauge>(parameters => parameters
            .Add(component => component.Label, "Progression")
            .AddChildContent<LyraArcGaugeScale>(scale => scale
                .AddChildContent<LyraArcGaugeScaleValue>(value => value
                    .Add(component => component.Value, 75)
                    .Add(component => component.ShowValue, false)
                    .Add(component => component.FormatValue, number => $"{number} %"))));

        var name = gauge.Find(".lyra-arc-gauge__svg").GetAttribute("aria-label");
        Assert.StartsWith("Progression", name, StringComparison.Ordinal);
        Assert.EndsWith("75 %", name, StringComparison.Ordinal);
    }

    [Fact]
    public void Gauge_AccessibleName_FollowsANewValue()
    {
        var value = 20d;
        var gauge = Render<LyraArcGauge>(parameters => parameters
            .Add(component => component.Label, "Charge")
            .AddChildContent<LyraArcGaugeScaleValue>(child => child.Add(component => component.Value, value)));
        Assert.EndsWith("20", gauge.Find("svg").GetAttribute("aria-label"), StringComparison.Ordinal);

        value = 64;
        gauge.Render(parameters => parameters
            .Add(component => component.Label, "Charge")
            .AddChildContent<LyraArcGaugeScaleValue>(child => child.Add(component => component.Value, value)));
        gauge.WaitForAssertion(() => Assert.EndsWith("64", gauge.Find("svg").GetAttribute("aria-label"), StringComparison.Ordinal));
    }

    [Fact]
    public void Chart_WithoutATableOfTheHost_WritesAHiddenTableOfItsSeries()
    {
        var chart = Render<LyraChart>(parameters => parameters
            .Add(component => component.Label, "Dossiers")
            .AddChildContent(builder =>
            {
                builder.OpenComponent<LyraCategoryAxis>(0);
                builder.AddAttribute(1, nameof(LyraCategoryAxis.Labels), Quarters);
                builder.CloseComponent();
                builder.OpenComponent<LyraColumnSeries>(2);
                builder.AddAttribute(3, nameof(LyraColumnSeries.Title), "Reçus");
                builder.AddAttribute(4, nameof(LyraColumnSeries.Data), (IReadOnlyList<LyraChartPoint>)[new(1, 12), new(2, 18)]);
                builder.CloseComponent();
                builder.OpenComponent<LyraLineSeries>(5);
                builder.AddAttribute(6, nameof(LyraLineSeries.Data), (IReadOnlyList<LyraChartPoint>)[new(1, 7)]);
                builder.CloseComponent();
                builder.OpenComponent<LyraMarkers>(7);
                builder.AddAttribute(8, nameof(LyraMarkers.Data), (IReadOnlyList<LyraChartPoint>)[new(1, 7)]);
                builder.CloseComponent();
            }));

        chart.WaitForAssertion(() =>
        {
            // Hidden by its block, not by itself: a table keeps the height of its rows under a 1px
            // height, and the page grew by it under every chart.
            var table = chart.Find("figure > .lyra-chart__tables.lyra-visually-hidden > table.lyra-chart__table");
            Assert.DoesNotContain("lyra-visually-hidden", table.ClassList);
            Assert.Equal("Dossiers", table.QuerySelector("caption")!.TextContent);
            // One column per drawn series (the markers only decorate one), an untitled one numbered.
            Assert.Equal(["Catégorie", "Reçus", "Série 2"], table.QuerySelectorAll("thead th").Select(cell => cell.TextContent));
            var rows = table.QuerySelectorAll("tbody tr");
            Assert.Equal(["T1", "12", "7"], rows[0].Children.Select(cell => cell.TextContent));
            Assert.Equal(["T2", "18", ""], rows[1].Children.Select(cell => cell.TextContent));
            Assert.Equal("row", rows[0].Children[0].GetAttribute("scope"));
        });
    }

    [Fact]
    public void Chart_WithATableOfTheHost_ShowsThatOneAndWritesNone()
    {
        var chart = Render<LyraChart>(parameters => parameters
            .Add(component => component.Label, "Dossiers")
            .Add(component => component.DataTableContent, (RenderFragment)(builder => builder.AddMarkupContent(0, "<table class=\"host\"></table>")))
            .AddChildContent<LyraColumnSeries>(series => series.Add(component => component.Data, [new LyraChartPoint(1, 12)])));

        Assert.Single(chart.FindAll(".lyra-chart__data table.host"));
        Assert.Empty(chart.FindAll(".lyra-chart__table"));
    }

    [Fact]
    public void Chart_IsDescribedOnlyWhenItHasADescription()
    {
        var bare = Render<LyraChart>(parameters => parameters.Add(component => component.Label, "Sans description"));
        var described = Render<LyraChart>(parameters => parameters
            .Add(component => component.Id, "decrit")
            .Add(component => component.Label, "Avec description")
            .Add(component => component.Description, "Ventes du semestre"));

        var svg = bare.Find("svg");
        Assert.Empty(bare.FindAll("desc"));
        Assert.Null(svg.GetAttribute("aria-describedby"));
        Assert.Empty(bare.FindAll("svg title"));
        Assert.False(string.IsNullOrEmpty(svg.GetAttribute("aria-label")));
        Assert.Equal("decrit-description", described.Find("svg").GetAttribute("aria-describedby"));
        Assert.Equal("Ventes du semestre", described.Find("#decrit-description").TextContent);
    }

    [Fact]
    public void PieChart_TableListsTheSlices_AndTheHoverTextUsesTheSharedSeparator()
    {
        var chart = Render<LyraChart>(parameters => parameters
            .Add(component => component.Label, "Origine")
            .AddChildContent<LyraPieSeries>(pie => pie
                .Add(component => component.Title, "Canal")
                .Add(component => component.Data, [new LyraChartSlice("Guichet", 46), new LyraChartSlice("Vide", 0), new LyraChartSlice("En ligne", 19)])));

        chart.WaitForAssertion(() =>
        {
            var table = chart.Find("table.lyra-chart__table");
            Assert.Equal("Canal", table.QuerySelector("caption")!.TextContent);
            Assert.Equal(["Guichet", "En ligne"], table.QuerySelectorAll("tbody th").Select(cell => cell.TextContent));
        });
        Assert.Equal("Guichet · 46", chart.Find(".lyra-chart__pie path").GetAttribute("data-lyra-tip"));
    }

    [Fact]
    public void DisplayedNumbers_FollowTheCurrentCulture_WhileGeometryStaysInvariant()
    {
        var previous = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("fr-FR");
            var labels = Render<LyraSeriesDataLabels>(parameters => parameters.Add(component => component.Data, [new LyraChartPoint(1, 2.5)]));
            var axis = Render<LyraValueAxis>(parameters => parameters
                .Add(component => component.Minimum, 0)
                .Add(component => component.Maximum, 1)
                .Add(component => component.TickCount, 2));
            var gauge = Render<LyraArcGaugeScaleValue>(parameters => parameters.Add(component => component.Value, 12.5));

            Assert.Equal("2,5", labels.Find("text").TextContent);
            Assert.Equal(["0", "0,5", "1"], axis.FindAll("text").Select(text => text.TextContent));
            Assert.Equal("12,5", gauge.Find("text").TextContent);
            Assert.DoesNotContain(",", labels.Find("text").GetAttribute("x"), StringComparison.Ordinal);
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }

    [Fact]
    public void HorizontalStackedColumns_SitEndToEnd_OnOneBandPlace()
    {
        var chart = Render<LyraChart>(parameters => parameters
            .Add(component => component.Label, "Empilé")
            .AddChildContent(builder =>
            {
                builder.OpenComponent<LyraValueAxis>(0);
                builder.AddAttribute(1, nameof(LyraValueAxis.Maximum), 100d);
                builder.CloseComponent();
                builder.OpenComponent<LyraColumnSeries>(2);
                builder.AddAttribute(3, nameof(LyraColumnSeries.Horizontal), true);
                builder.AddAttribute(4, nameof(LyraColumnSeries.Stacked), true);
                builder.AddAttribute(5, nameof(LyraColumnSeries.Data), (IReadOnlyList<LyraChartPoint>)[new(1, 30), new(2, 10)]);
                builder.CloseComponent();
                builder.OpenComponent<LyraColumnSeries>(6);
                builder.AddAttribute(7, nameof(LyraColumnSeries.Horizontal), true);
                builder.AddAttribute(8, nameof(LyraColumnSeries.Stacked), true);
                builder.AddAttribute(9, nameof(LyraColumnSeries.Data), (IReadOnlyList<LyraChartPoint>)[new(1, 20), new(2, 40)]);
                builder.CloseComponent();
            }));

        chart.WaitForAssertion(() =>
        {
            var groups = chart.FindAll(".lyra-chart__bars--stacked");
            Assert.Equal(2, groups.Count);
            var first = groups[0].QuerySelectorAll("rect");
            var second = groups[1].QuerySelectorAll("rect");
            for (var index = 0; index < 2; index++)
            {
                Assert.Equal(Number(first[index], "x") + Number(first[index], "width"), Number(second[index], "x"), 6);
                Assert.Equal(Number(first[index], "y"), Number(second[index], "y"), 6);
            }
        });
    }

    [Fact]
    public void Legend_ReadsTheTitledSeries_WithTheirColours()
    {
        var chart = Render<LyraChart>(parameters => parameters
            .Add(component => component.Label, "Légende")
            .AddChildContent(builder =>
            {
                Child<LyraLineSeries>(builder, 0, (nameof(LyraLineSeries.Title), "Dépôts"), (nameof(LyraLineSeries.ColorIndex), 5), (nameof(LyraLineSeries.Data), (IReadOnlyList<LyraChartPoint>)[new(0, 1), new(1, 2)]));
                Child<LyraMarkers>(builder, 4, (nameof(LyraMarkers.Data), (IReadOnlyList<LyraChartPoint>)[new(0, 1)]));
                Child<LyraAreaSeries>(builder, 6, (nameof(LyraAreaSeries.Title), "Décisions"), (nameof(LyraAreaSeries.ColorIndex), 10), (nameof(LyraAreaSeries.Data), (IReadOnlyList<LyraChartPoint>)[new(0, 1), new(1, 3)]));
                Child<LyraLegend>(builder, 10, (nameof(LyraLegend.Placement), LyraLegendPlacement.Bottom));
            }));

        chart.WaitForAssertion(() =>
        {
            var items = chart.FindAll("ul.lyra-chart__legend--below li");
            Assert.Equal(["Dépôts", "Décisions"], items.Select(item => item.TextContent));
            Assert.Contains("lyra-chart-color-5", items[0].QuerySelector(".lyra-chart__swatch")!.ClassList);
            Assert.Contains("lyra-chart-color-2", items[1].QuerySelector(".lyra-chart__swatch")!.ClassList);
        });
    }

    private static double Number(AngleSharp.Dom.IElement element, string attribute) =>
        double.Parse(element.GetAttribute(attribute)!, CultureInfo.InvariantCulture);
}

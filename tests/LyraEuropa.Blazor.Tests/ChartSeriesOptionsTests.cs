using System.Globalization;
using Bunit;
using LyraEuropa.Blazor.Components;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;

namespace LyraEuropa.Blazor.Tests;

/// <summary>
/// The chart options the migration asked for: dashed series, one shared hover text per category,
/// and a legend above the drawing.
/// </summary>
public sealed class ChartSeriesOptionsTests : LyraBunitContext
{
    [Fact]
    public void Dashed_AddsTheDashedModifierToALineAndToAnAreaOutline_OnlyWhenAsked()
    {
        var chart = Render<LyraChart>(parameters => parameters
            .Add(component => component.Label, "Objectif")
            .AddChildContent(builder =>
            {
                Line(builder, 0, "Plein", Points(1, 2, 3), dashed: false);
                Line(builder, 10, "Objectif", Points(2, 2, 2), dashed: true);
                Area(builder, 20, "Aire", Points(1, 1, 1), dashed: true);
                Area(builder, 30, "Aire pleine", Points(1, 2, 1), dashed: false);
            }));

        chart.WaitForAssertion(() =>
        {
            var lines = chart.FindAll("polyline.lyra-chart__line");
            Assert.DoesNotContain("lyra-chart__line--dashed", lines[0].ClassList);
            Assert.Contains("lyra-chart__line--dashed", lines[1].ClassList);
            var areas = chart.FindAll("polygon.lyra-chart__area");
            // The area keeps its base class, hence its fill; only the outline takes the dashes.
            Assert.Contains("lyra-chart__area--dashed", areas[0].ClassList);
            Assert.Contains("lyra-chart__area", areas[0].ClassList);
            Assert.DoesNotContain("lyra-chart__area--dashed", areas[1].ClassList);
            Assert.DoesNotContain("style=", chart.Markup, StringComparison.OrdinalIgnoreCase);
        });
    }

    [Fact]
    public void Dashed_StackedArea_KeepsBothModifiers()
    {
        var area = Render<LyraAreaSeries>(parameters => parameters
            .Add(component => component.Data, Points(1, 2))
            .Add(component => component.Stacked, true)
            .Add(component => component.Dashed, true));

        var classes = area.Find("polygon").ClassList;
        Assert.Contains("lyra-chart__area--stacked", classes);
        Assert.Contains("lyra-chart__area--dashed", classes);
    }

    [Fact]
    public void Stylesheet_DashesTheModifiers_AndKeepsTheirStrokeNonScaling()
    {
        var css = StylesheetSource.Read();

        Assert.Matches(@"\.lyra-chart__line--dashed \{ stroke-dasharray: [0-9 ]+; \}", css);
        Assert.Matches(@"\.lyra-chart__area--dashed \{ stroke-dasharray: [0-9 ]+; \}", css);
        // The dashed elements keep their base classes, which hold the non-scaling stroke.
        Assert.Matches(@"\.lyra-chart__line,\s*\.lyra-chart__area,[^{]*\{ vector-effect: non-scaling-stroke; \}", css);
        Assert.Contains(".lyra-chart__hover-band { fill: transparent; pointer-events: all; }", css, StringComparison.Ordinal);
    }

    [Fact]
    public void SharedTooltip_Off_DrawsNoBand_AndKeepsThePerPointHoverTexts()
    {
        var chart = RenderMonthly(shared: false, format: null);

        chart.WaitForAssertion(() =>
        {
            Assert.Empty(chart.FindAll(".lyra-chart__hover"));
            Assert.Equal(3, chart.FindAll(".lyra-chart__columns rect").Count);
            Assert.Equal($"Fév · {12.ToString(CultureInfo.CurrentCulture)}", chart.FindAll(".lyra-chart__columns rect")[1].GetAttribute("data-lyra-tip"));
        });
    }

    [Fact]
    public void SharedTooltip_DrawsOneHiddenBandPerCategory_OverTheSeries_NamingEverySeriesInOrder()
    {
        var chart = RenderMonthly(shared: true, format: null);

        chart.WaitForAssertion(() =>
        {
            var group = chart.Find(".lyra-chart__hover");
            Assert.Equal("true", group.GetAttribute("aria-hidden"));
            // Last in the drawing (the group of its parts, the last element of the SVG), so the bands lie
            // over the series and catch the pointer.
            Assert.Contains("lyra-chart__parts", chart.Find("svg").Children.Last().ClassList);
            Assert.Contains("lyra-chart__hover", chart.Find(".lyra-chart__parts").Children.Last().ClassList);
            var bands = chart.FindAll(".lyra-chart__hover-band");
            Assert.Equal(3, bands.Count);
            var culture = CultureInfo.CurrentCulture;
            Assert.Equal(
                $"Fév\nVentes · {12.ToString(culture)}\nSérie 2 · {7.5.ToString(culture)}",
                bands[1].GetAttribute("data-lyra-tip")!);
            Assert.Empty(chart.FindAll(".lyra-chart__hover-band[style]"));
        });
    }

    [Fact]
    public void SharedTooltip_BandsTileThePlot_OneCategoryBandEach()
    {
        var chart = RenderMonthly(shared: true, format: null);

        chart.WaitForAssertion(() =>
        {
            var bands = chart.FindAll(".lyra-chart__hover-band");
            var plotLeft = 14d;
            var plotRight = 96d;
            var band = (plotRight - plotLeft) / 3;
            for (var index = 0; index < bands.Count; index++)
            {
                Assert.Equal(plotLeft + (index * band), Number(bands[index], "x"), 3);
                Assert.Equal(band, Number(bands[index], "width"), 3);
                Assert.Equal(LyraChartContext.PlotTop, Number(bands[index], "y"), 3);
                Assert.Equal(LyraChartContext.PlotBottom - LyraChartContext.PlotTop, Number(bands[index], "height"), 3);
            }

            // The column of a category stands inside that category's band.
            var column = chart.FindAll(".lyra-chart__columns rect")[2];
            var middle = Number(column, "x") + (Number(column, "width") / 2);
            Assert.InRange(middle, Number(bands[2], "x"), Number(bands[2], "x") + Number(bands[2], "width"));
        });
    }

    [Fact]
    public void SharedTooltip_LinesAlone_SplitThePlotHalfwayBetweenTheirPoints()
    {
        var chart = Render<LyraChart>(parameters => parameters
            .Add(component => component.Label, "Courbe")
            .Add(component => component.SharedTooltip, true)
            .AddChildContent(builder => Line(builder, 0, "Taux", Points(1, 2, 3), dashed: false)));

        chart.WaitForAssertion(() =>
        {
            var bands = chart.FindAll(".lyra-chart__hover-band");
            Assert.Equal(3, bands.Count);
            // Points at 14, 55 and 96: the bands meet halfway, at 34.5 and 75.5.
            Assert.Equal(14, Number(bands[0], "x"), 3);
            Assert.Equal(20.5, Number(bands[0], "width"), 3);
            Assert.Equal(34.5, Number(bands[1], "x"), 3);
            Assert.Equal(41, Number(bands[1], "width"), 3);
            Assert.Equal(96, Number(bands[2], "x") + Number(bands[2], "width"), 3);
            // Without a category axis, the category is the X value of the point.
            Assert.StartsWith($"{1.ToString(CultureInfo.CurrentCulture)}\nTaux · ", bands[1].GetAttribute("data-lyra-tip")!, StringComparison.Ordinal);
        });
    }

    [Fact]
    public void SharedTooltip_WritesTheValuesWithTheValueAxisFormat()
    {
        var chart = RenderMonthly(shared: true, format: value => $"{value:0.00} %");

        chart.WaitForAssertion(() =>
        {
            var text = chart.FindAll(".lyra-chart__hover-band")[0].GetAttribute("data-lyra-tip");
            var culture = CultureInfo.CurrentCulture;
            Assert.Equal($"Jan\nVentes · {10.ToString("0.00", culture)} %\nSérie 2 · {5.ToString("0.00", culture)} %", text);
        });
    }

    [Fact]
    public void SharedTooltip_HorizontalBars_StackTheBandsDownThePlot()
    {
        var chart = Render<LyraChart>(parameters => parameters
            .Add(component => component.Label, "Pays")
            .Add(component => component.SharedTooltip, true)
            .AddChildContent(builder =>
            {
                builder.OpenComponent<LyraCategoryAxis>(0);
                builder.AddAttribute(1, nameof(LyraCategoryAxis.Labels), (IReadOnlyList<string>)["FR", "DE"]);
                builder.CloseComponent();
                builder.OpenComponent<LyraColumnSeries>(2);
                builder.AddAttribute(3, nameof(LyraColumnSeries.Data), Points(4, 6));
                builder.AddAttribute(4, nameof(LyraColumnSeries.Horizontal), true);
                builder.AddAttribute(5, nameof(LyraColumnSeries.Title), "Dossiers");
                builder.CloseComponent();
            }));

        chart.WaitForAssertion(() =>
        {
            var bands = chart.FindAll(".lyra-chart__hover-band");
            Assert.Equal(2, bands.Count);
            var half = (LyraChartContext.PlotBottom - LyraChartContext.PlotTop) / 2;
            Assert.Equal(LyraChartContext.PlotTop, Number(bands[0], "y"), 3);
            Assert.Equal(half, Number(bands[0], "height"), 3);
            Assert.Equal(14, Number(bands[1], "x"), 3);
            Assert.Equal($"DE\nDossiers · {6.ToString(CultureInfo.CurrentCulture)}", bands[1].GetAttribute("data-lyra-tip")!);
        });
    }

    [Fact]
    public void SharedTooltip_PieAlone_DrawsNoBand()
    {
        var chart = Render<LyraChart>(parameters => parameters
            .Add(component => component.Label, "Origine")
            .Add(component => component.SharedTooltip, true)
            .AddChildContent<LyraPieSeries>(pie => pie.Add(component => component.Data, [new LyraChartSlice("A", 1), new LyraChartSlice("B", 2)])));

        chart.WaitForAssertion(() =>
        {
            Assert.Equal(2, chart.FindAll(".lyra-chart__pie path").Count);
            Assert.Empty(chart.FindAll(".lyra-chart__hover"));
        });
    }

    [Fact]
    public void Legend_Top_IsAnHtmlListBeforeTheDrawing_AndThePlotTakesTheFullWidth()
    {
        var chart = Render<LyraChart>(parameters => parameters
            .Add(component => component.Label, "Légende")
            .AddChildContent(builder =>
            {
                ChartRenderTreeHelpers.Child<LyraGridLines>(builder, 0);
                Line(builder, 1, "Taux", Points(1, 2), dashed: false);
                ChartRenderTreeHelpers.Child<LyraLegend>(builder, 20, (nameof(LyraLegend.Placement), LyraLegendPlacement.Top));
            }));

        chart.WaitForAssertion(() =>
        {
            Assert.Empty(chart.FindAll("svg .lyra-chart__legend"));
            Assert.Empty(chart.FindAll("ul.lyra-chart__legend--below"));
            var figure = chart.Find("figure");
            var list = figure.Children[0];
            Assert.Equal("UL", list.TagName);
            Assert.Contains("lyra-chart__legend--above", list.ClassList);
            Assert.False(string.IsNullOrWhiteSpace(list.GetAttribute("aria-label")));
            Assert.Equal("svg", figure.Children[1].LocalName);
            Assert.Equal("Taux", list.QuerySelector("li")!.TextContent);
            Assert.All(chart.FindAll(".lyra-chart__grid-lines line"), line => Assert.Equal("96", line.GetAttribute("x2")));
        });
    }

    [Fact]
    public void Stylesheet_LaysTheLegendAboveOutLikeTheOneBelow()
    {
        var css = StylesheetSource.Read();

        Assert.Contains(".lyra-chart__legend--below,\n.lyra-chart__legend--above { color: var(--lyra-color-text); display: flex;", css.ReplaceLineEndings("\n"), StringComparison.Ordinal);
        Assert.Contains(".lyra-chart__legend--above { margin: 0 0 var(--lyra-space-xs); }", css, StringComparison.Ordinal);
    }

    /// <summary>
    /// Three months, a titled column series and an untitled line series (named by the localized
    /// fallback), with the shared tooltip when <paramref name="shared"/> and an axis format when given.
    /// </summary>
    private IRenderedComponent<LyraChart> RenderMonthly(bool shared, Func<double, string>? format) =>
        Render<LyraChart>(parameters => parameters
            .Add(component => component.Label, "Ventes")
            .Add(component => component.SharedTooltip, shared)
            .AddChildContent(builder =>
            {
                builder.OpenComponent<LyraCategoryAxis>(0);
                builder.AddAttribute(1, nameof(LyraCategoryAxis.Labels), (IReadOnlyList<string>)["Jan", "Fév", "Mar"]);
                builder.CloseComponent();
                builder.OpenComponent<LyraValueAxis>(2);
                builder.AddAttribute(3, nameof(LyraValueAxis.Maximum), 20d);
                if (format is not null)
                {
                    builder.AddAttribute(4, nameof(LyraValueAxis.FormatValue), format);
                }

                builder.CloseComponent();
                builder.OpenComponent<LyraColumnSeries>(5);
                builder.AddAttribute(6, nameof(LyraColumnSeries.Data), Points(10, 12, 14));
                builder.AddAttribute(7, nameof(LyraColumnSeries.Title), "Ventes");
                builder.CloseComponent();
                builder.OpenComponent<LyraLineSeries>(8);
                builder.AddAttribute(9, nameof(LyraLineSeries.Data), Points(5, 7.5, 9));
                builder.CloseComponent();
            }));

    private static void Line(RenderTreeBuilder builder, int sequence, string title, IReadOnlyList<LyraChartPoint> data, bool dashed)
    {
        builder.OpenComponent<LyraLineSeries>(sequence);
        builder.AddAttribute(sequence + 1, nameof(LyraLineSeries.Data), data);
        builder.AddAttribute(sequence + 2, nameof(LyraLineSeries.Title), title);
        builder.AddAttribute(sequence + 3, nameof(LyraLineSeries.Dashed), dashed);
        builder.CloseComponent();
    }

    private static void Area(RenderTreeBuilder builder, int sequence, string title, IReadOnlyList<LyraChartPoint> data, bool dashed)
    {
        builder.OpenComponent<LyraAreaSeries>(sequence);
        builder.AddAttribute(sequence + 1, nameof(LyraAreaSeries.Data), data);
        builder.AddAttribute(sequence + 2, nameof(LyraAreaSeries.Title), title);
        builder.AddAttribute(sequence + 3, nameof(LyraAreaSeries.Dashed), dashed);
        builder.CloseComponent();
    }

    private static IReadOnlyList<LyraChartPoint> Points(params double[] values) =>
        [.. values.Select((value, index) => new LyraChartPoint(index, value))];

    private static double Number(AngleSharp.Dom.IElement element, string attribute) =>
        double.Parse(element.GetAttribute(attribute)!, CultureInfo.InvariantCulture);
}

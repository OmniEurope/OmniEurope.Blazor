using System.Globalization;
using Bunit;
using LyraEuropa.Blazor.Components;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using static LyraEuropa.Blazor.Tests.ChartRenderTreeHelpers;

namespace LyraEuropa.Blazor.Tests;

/// <summary>
/// What the pointer finds on a chart, on by default: the nearest point of a line, the column or bar under
/// it, and a label inside a bar that reads on that bar. The hover states themselves, the package tooltip
/// and the colour of a label are computed by a browser, not here.
/// </summary>
public sealed class ChartHoverHighlightTests : LyraBunitContext
{
    private IRenderedComponent<LyraChart> Chart(Action<RenderTreeBuilder> parts, bool highlight = true, bool shared = false) =>
        Render<LyraChart>(parameters => parameters
            .Add(component => component.Label, "Coûts")
            .Add(component => component.HighlightOnHover, highlight)
            .Add(component => component.SharedTooltip, shared)
            .AddChildContent(parts.Invoke));

    private static (double X, double Y)[] Reach(AngleSharp.Dom.IElement zone) =>
        [.. zone.QuerySelector(".lyra-chart__point-reach")!.GetAttribute("points")!.Split(' ').Select(pair =>
        {
            var parts = pair.Split(',');
            return (double.Parse(parts[0], CultureInfo.InvariantCulture), double.Parse(parts[1], CultureInfo.InvariantCulture));
        })];

    private static (double X, double Y) Dot(AngleSharp.Dom.IElement zone)
    {
        var dot = zone.QuerySelector(".lyra-chart__point-mark")!;
        return (double.Parse(dot.GetAttribute("cx")!, CultureInfo.InvariantCulture), double.Parse(dot.GetAttribute("cy")!, CultureInfo.InvariantCulture));
    }

    private IRenderedComponent<LyraChart> TwoLines(bool isolate) =>
        Render<LyraChart>(parameters => parameters
            .Add(component => component.Label, "Coûts")
            .Add(component => component.IsolateLineOnClick, isolate)
            .AddChildContent(builder =>
            {
                Child<LyraValueAxis>(builder, 0, ("Automatic", true));
                Child<LyraLineSeries>(builder, 10, ("Data", Points(10, 20)), ("Title", "Petite"), ("ColorIndex", 0));
                Child<LyraLineSeries>(builder, 20, ("Data", Points(1000, 2000)), ("Title", "Grande"), ("ColorIndex", 1));
                Child<LyraLegend>(builder, 30);
            }));

    private static string Ticks(IRenderedComponent<LyraChart> chart) =>
        string.Join('|', chart.FindAll(".lyra-chart__axis text").Select(text => text.TextContent));

    [Fact]
    public void IsolateLineOnClick_KeepsTheSeriesClicked_RescalesTheAxis_AndTheLegendBringsTheOtherBack()
    {
        var chart = TwoLines(isolate: true);
        chart.WaitForAssertion(() => Assert.Equal(2, chart.FindAll("polyline.lyra-chart__line").Count));
        var ticks = Ticks(chart);
        Assert.Contains("lyra-chart--isolate-line", chart.Find("figure").ClassList);

        chart.FindAll(".lyra-chart__point-zone.lyra-chart-color-0")[0].Click();

        chart.WaitForAssertion(() =>
        {
            Assert.Contains("lyra-chart-color-0", Assert.Single(chart.FindAll("polyline.lyra-chart__line")).ClassList);
            Assert.NotEqual(ticks, Ticks(chart));
        });

        chart.Find("[aria-pressed=\"false\"]").Click();

        chart.WaitForAssertion(() =>
        {
            Assert.Equal(2, chart.FindAll("polyline.lyra-chart__line").Count);
            Assert.Equal(ticks, Ticks(chart));
        });
    }

    [Fact]
    public void IsolateLineOnClick_IsOffByDefault_AndTheZonesTakeNoClick()
    {
        var chart = TwoLines(isolate: false);
        chart.WaitForAssertion(() => Assert.Equal(2, chart.FindAll("polyline.lyra-chart__line").Count));

        Assert.DoesNotContain("lyra-chart--isolate-line", chart.Find("figure").ClassList);
        Assert.Throws<MissingEventHandlerException>(() => chart.FindAll(".lyra-chart__point-zone")[0].Click());
    }

    [Fact]
    public void ALine_IsCutIntoOneZonePerPoint_MeetingHalfwayBetweenPoints()
    {
        var chart = Chart(builder => Child<LyraLineSeries>(builder, 0, ("Data", Points(10, 40, 20))));

        chart.WaitForAssertion(() =>
        {
            var zones = chart.FindAll(".lyra-chart__point-zone");
            Assert.Equal(3, zones.Count);
            var (first, middle, last) = (Reach(zones[0]), Reach(zones[1]), Reach(zones[2]));
            // The first and last points have one half, the middle one both; each zone holds its point.
            Assert.Equal(2, first.Length);
            Assert.Equal(3, middle.Length);
            Assert.Equal(2, last.Length);
            Assert.Equal(Dot(zones[0]), first[0]);
            Assert.Equal(Dot(zones[1]), middle[1]);
            Assert.Equal(Dot(zones[2]), last[^1]);
            // Each zone ends where the next begins, at the middle of the segment: no gap, no overlap.
            Assert.Equal(first[^1], middle[0]);
            Assert.Equal(middle[^1], last[0]);
            Assert.Equal((Dot(zones[0]).X + Dot(zones[1]).X) / 2, middle[0].X, 2);
            Assert.Equal((Dot(zones[0]).Y + Dot(zones[1]).Y) / 2, middle[0].Y, 2);
        });
    }

    [Fact]
    public void TheZonesComeAfterTheMarkers_SoThePointerFindsThemOnADot()
    {
        var data = Points(10, 40);
        var chart = Chart(builder =>
        {
            Child<LyraLineSeries>(builder, 0, ("Data", data));
            Child<LyraMarkers>(builder, 10, ("Data", data));
        });

        chart.WaitForAssertion(() =>
        {
            var groups = chart.Find(".lyra-chart__parts").Children.Select(child => child.GetAttribute("class") ?? string.Empty).ToList();
            Assert.True(groups.FindIndex(name => name.Contains("lyra-chart__markers", StringComparison.Ordinal))
                < groups.FindIndex(name => name.Contains("lyra-chart__point-hover", StringComparison.Ordinal)));
            Assert.Equal("true", chart.Find(".lyra-chart__point-hover").GetAttribute("aria-hidden"));
        });
    }

    [Fact]
    public void AZone_ShowsTheLabelOfTheHostAsItIs_InThePackageTooltip()
    {
        var chart = Chart(builder => Child<LyraLineSeries>(builder, 0, ("Title", "Modèle"), ("ColorIndex", 3),
            ("Data", new[] { new LyraChartPoint(0, 12, "Nord · 12 €"), new LyraChartPoint(1, 30, "Sud · 30 €") })));

        chart.WaitForAssertion(() =>
        {
            var zones = chart.FindAll(".lyra-chart__point-zone");
            Assert.Equal(["Nord · 12 €", "Sud · 30 €"], zones.Select(zone => zone.GetAttribute("data-lyra-tip")));
            Assert.Contains("lyra-chart-color-3", zones[0].GetAttribute("class"), StringComparison.Ordinal);
        });
    }

    [Fact]
    public void WithoutALabel_AZone_NamesTheSeries_TheCategoryAndTheValue()
    {
        var chart = Chart(builder =>
        {
            Child<LyraCategoryAxis>(builder, 0, ("Labels", new[] { "lun.", "mar." }));
            Child<LyraLineSeries>(builder, 10, ("Title", "Opus"), ("Data", Points(12, 30)));
            Child<LyraLineSeries>(builder, 20, ("ColorIndex", 1), ("Data", Points(5, 6)));
        });

        chart.WaitForAssertion(() =>
        {
            var texts = chart.FindAll(".lyra-chart__point-zone").Select(zone => zone.GetAttribute("data-lyra-tip")).ToList();
            Assert.Equal(["Opus · lun. · 12", "Opus · mar. · 30", "lun. · 5", "mar. · 6"], texts);
        });
    }

    [Fact]
    public void ALonePoint_StillHasAZoneToHover()
    {
        var chart = Chart(builder => Child<LyraLineSeries>(builder, 0, ("Data", Points(10))));

        chart.WaitForAssertion(() =>
        {
            var reach = Reach(chart.Find(".lyra-chart__point-zone"));
            Assert.Equal(2, reach.Length);
            Assert.Equal(reach[0], reach[1]);
        });
    }

    [Fact]
    public void TheZonesLeaveAColumnChartAlone()
    {
        var chart = Chart(builder => Child<LyraColumnSeries>(builder, 0, ("Data", Points(10, 20))));

        chart.WaitForAssertion(() => Assert.Equal(2, chart.FindAll(".lyra-chart__columns rect").Count));
        Assert.Empty(chart.FindAll(".lyra-chart__point-hover"));
    }

    [Fact]
    public void Off_TheChartDrawsNoZone_AndItsBarsStayStill()
    {
        var chart = Chart(builder => Child<LyraLineSeries>(builder, 0, ("Data", Points(10, 20))), highlight: false);

        chart.WaitForAssertion(() => Assert.Single(chart.FindAll("polyline.lyra-chart__line")));
        Assert.Empty(chart.FindAll(".lyra-chart__point-zone"));
        Assert.Contains("lyra-chart--no-highlight", chart.Find("figure").GetAttribute("class"), StringComparison.Ordinal);
    }

    [Fact]
    public void On_TheFigureCarriesNoClassOfItsOwn()
    {
        var chart = Chart(builder => Child<LyraColumnSeries>(builder, 0, ("Data", Points(10, 20))));

        Assert.DoesNotContain("lyra-chart--no-highlight", chart.Find("figure").GetAttribute("class"), StringComparison.Ordinal);
    }

    [Fact]
    public void ASharedTooltip_Replaces_TheHover_ItWouldCover()
    {
        var chart = Chart(builder => Child<LyraLineSeries>(builder, 0, ("Data", Points(10, 20))), shared: true);

        chart.WaitForAssertion(() => Assert.Equal(2, chart.FindAll(".lyra-chart__hover-band").Count));
        Assert.Empty(chart.FindAll(".lyra-chart__point-zone"));
        Assert.Contains("lyra-chart--no-highlight", chart.Find("figure").GetAttribute("class"), StringComparison.Ordinal);
    }

    [Fact]
    public async Task AChartWithALine_TurnsThePackageTooltipsOn_AndOffWhenItGoes()
    {
        var module = JSInterop.SetupModule(LyraModules.Tooltip);
        module.SetupVoid("installPackageTooltips").SetVoidResult();
        module.SetupVoid("uninstallPackageTooltips").SetVoidResult();

        var chart = Chart(builder => Child<LyraLineSeries>(builder, 0, ("Data", Points(10, 20))));

        chart.WaitForAssertion(() => Assert.Single(module.Invocations["installPackageTooltips"]));
        chart.Render();
        Assert.Single(module.Invocations["installPackageTooltips"]);
        await DisposeComponentsAsync();
        Assert.Single(module.Invocations["uninstallPackageTooltips"]);
    }

    [Fact]
    public void AChartOfMarkersAlone_TurnsThePackageTooltipsOn()
    {
        var module = JSInterop.SetupModule(LyraModules.Tooltip);
        module.SetupVoid("installPackageTooltips").SetVoidResult();

        var chart = Chart(builder => Child<LyraMarkers>(builder, 0, ("Data", Points(10, 20))));

        chart.WaitForAssertion(() => Assert.Single(module.Invocations["installPackageTooltips"]));
        Assert.NotEmpty(chart.FindAll("[data-lyra-tip]"));
    }

    [Fact]
    public void AChartWithBarsLoadsTheTooltipScript_ButNotOneWithBothOff()
    {
        var module = JSInterop.SetupModule(LyraModules.Tooltip);

        var off = Render<LyraChart>(parameters => parameters
            .Add(component => component.Label, "Ventes")
            .Add(component => component.Tooltips, false)
            .Add(component => component.HighlightOnHover, false)
            .Add(component => component.ChildContent, (RenderFragment)(builder => Child<LyraLineSeries>(builder, 0, ("Data", Points(10, 20))))));
        off.WaitForAssertion(() => Assert.Single(off.FindAll("polyline")));
        Assert.Empty(module.Invocations);

        var bars = Chart(builder => Child<LyraColumnSeries>(builder, 0, ("Data", Points(10, 20))));
        bars.WaitForAssertion(() => Assert.NotEmpty(module.Invocations));
    }

    /// <summary>A long bar and a bar too short to hold its label.</summary>
    private static readonly LyraChartPoint[] OpusAndOthers = [new(0, 90, "Opus · 90%"), new(1, 2, "Autres · 2%")];

    /// <summary>A first series in colour 2 and a second over the same values, labelled inside its bars.</summary>
    private IRenderedComponent<LyraChart> TwoSeriesOfTheSameValues(params (string Name, object? Value)[] second)
    {
        var data = Points(10, 20);
        return Chart(builder =>
        {
            Child<LyraColumnSeries>(builder, 0, ("Data", data), ("ColorIndex", 2));
            Child<LyraColumnSeries>(builder, 10, [("Data", data), .. second]);
            Child<LyraSeriesDataLabels>(builder, 20, ("Data", data), ("Inside", true));
        });
    }

    private static void AssertEveryLabelReadsOnABarOfColour2(IRenderedComponent<LyraChart> chart) =>
        chart.WaitForAssertion(() => Assert.All(
            chart.FindAll(".lyra-chart__labels text"),
            label => Assert.Equal("lyra-chart__label-on-bar lyra-chart-color-2", label.GetAttribute("class"))));

    private static void AssertEveryLabelStartsInsideTheFirstBar(IRenderedComponent<LyraChart> chart, IEnumerable<AngleSharp.Dom.IElement> labels)
    {
        var start = double.Parse(chart.FindAll(".lyra-chart__bars rect")[0].GetAttribute("x")!, CultureInfo.InvariantCulture);
        Assert.All(labels, label => Assert.Equal(start + 1.5, double.Parse(label.GetAttribute("x")!, CultureInfo.InvariantCulture), 3));
    }

    private IRenderedComponent<LyraChart> Bars(LyraChartPoint[] data, bool horizontal, bool contrast = true, int color = 2) =>
        Chart(builder =>
        {
            Child<LyraColumnSeries>(builder, 0, ("Data", data), ("Horizontal", horizontal), ("ColorByPoint", true), ("ColorIndex", color));
            Child<LyraSeriesDataLabels>(builder, 10, ("Data", data), ("Inside", true), ("InsideContrast", contrast));
        });

    [Theory]
    [InlineData(3, false)]
    [InlineData(2, true)]
    public void TwoSeriesOfTheSameValues_InDifferentColours_LeaveALabelWithoutABarToReadOn(int color, bool colorByPoint)
    {
        var chart = TwoSeriesOfTheSameValues(("ColorIndex", color), ("ColorByPoint", colorByPoint));

        chart.WaitForAssertion(() =>
        {
            var labels = chart.FindAll(".lyra-chart__labels text");
            Assert.Equal(2, labels.Count);
            Assert.All(labels, label => Assert.DoesNotContain("lyra-chart__label-on-bar", label.GetAttribute("class") ?? string.Empty, StringComparison.Ordinal));
        });
    }

    [Fact]
    public void TwoSeriesOfTheSameValues_InTheSameColour_StillGiveALabelItsBar()
    {
        var chart = TwoSeriesOfTheSameValues(("ColorIndex", 2));

        AssertEveryLabelReadsOnABarOfColour2(chart);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ALabelOnAStackedSeries_ReadsOnItsBar(bool horizontal)
    {
        var data = Points(80, 60);
        var chart = Chart(builder =>
        {
            Child<LyraColumnSeries>(builder, 0, ("Data", data), ("Horizontal", horizontal), ("Stacked", true), ("ColorIndex", 2));
            Child<LyraSeriesDataLabels>(builder, 10, ("Data", data), ("Inside", true));
        });

        AssertEveryLabelReadsOnABarOfColour2(chart);
    }

    [Fact]
    public void LabelsInsideWithoutAChart_HaveNoBarToReadOn()
    {
        var labels = Render<LyraSeriesDataLabels>(parameters => parameters
            .Add(component => component.Data, Points(10, 20))
            .Add(component => component.Inside, true));

        var texts = labels.FindAll("text");
        Assert.Equal(2, texts.Count);
        Assert.All(texts, label => Assert.Null(label.GetAttribute("class")));
    }

    [Fact]
    public void ALabelItsBarHolds_TakesTheColourOfThatBar_AndStaysInIt()
    {
        var data = new[] { new LyraChartPoint(0, 80, "Opus · 80%"), new LyraChartPoint(1, 60, "Sonnet · 60%") };
        var chart = Bars(data, horizontal: true);

        chart.WaitForAssertion(() =>
        {
            var labels = chart.FindAll(".lyra-chart__labels text");
            Assert.Equal(["lyra-chart__label-on-bar lyra-chart-color-2", "lyra-chart__label-on-bar lyra-chart-color-3"], labels.Select(label => label.GetAttribute("class")));
            AssertEveryLabelStartsInsideTheFirstBar(chart, labels);
        });
    }

    [Fact]
    public void ALabelTooLongForItsBar_IsWrittenPastItsEnd_InTheTextColour()
    {
        var chart = Bars(OpusAndOthers, horizontal: true);

        chart.WaitForAssertion(() =>
        {
            var labels = chart.FindAll(".lyra-chart__labels text");
            Assert.NotNull(labels[0].GetAttribute("class"));
            Assert.Null(labels[1].GetAttribute("class"));
            var bar = chart.FindAll(".lyra-chart__bars rect")[1];
            var end = double.Parse(bar.GetAttribute("x")!, CultureInfo.InvariantCulture) + double.Parse(bar.GetAttribute("width")!, CultureInfo.InvariantCulture);
            Assert.Equal(end + 1.5, double.Parse(labels[1].GetAttribute("x")!, CultureInfo.InvariantCulture), 2);
        });
    }

    [Fact]
    public void AColumn_HoldsItsLabelUnderItsTop_AndALabelWiderThanTheColumnGoesAbove()
    {
        var chart = Bars(Points(80, 2), horizontal: false);
        var wide = Bars([new LyraChartPoint(0, 80, new string('x', 80))], horizontal: false);

        chart.WaitForAssertion(() =>
        {
            var labels = chart.FindAll(".lyra-chart__labels text");
            var columns = chart.FindAll(".lyra-chart__columns rect");
            var top = double.Parse(columns[0].GetAttribute("y")!, CultureInfo.InvariantCulture);
            Assert.NotNull(labels[0].GetAttribute("class"));
            Assert.Equal(top + 1.5, double.Parse(labels[0].GetAttribute("y")!, CultureInfo.InvariantCulture), 2);
            // Too low to hold its text: above the column.
            Assert.Null(labels[1].GetAttribute("class"));
            Assert.True(double.Parse(labels[1].GetAttribute("y")!, CultureInfo.InvariantCulture) < double.Parse(columns[1].GetAttribute("y")!, CultureInfo.InvariantCulture));
        });
        wide.WaitForAssertion(() => Assert.Null(wide.Find(".lyra-chart__labels text").GetAttribute("class")));
    }

    [Fact]
    public void WithoutContrast_EveryLabelStaysInside_WithTheOutline()
    {
        var chart = Bars(OpusAndOthers, horizontal: true, contrast: false);

        chart.WaitForAssertion(() =>
        {
            var labels = chart.FindAll(".lyra-chart__labels--inside text");
            Assert.Equal(2, labels.Count);
            Assert.All(labels, label => Assert.Null(label.GetAttribute("class")));
            AssertEveryLabelStartsInsideTheFirstBar(chart, labels);
        });
    }

    [Fact]
    public void ALabelInsideALine_HasNoBarToFollow_AndKeepsTheOutline()
    {
        var data = Points(10, 20);
        var chart = Chart(builder =>
        {
            Child<LyraLineSeries>(builder, 0, ("Data", data));
            Child<LyraSeriesDataLabels>(builder, 10, ("Data", data), ("Inside", true));
        });

        chart.WaitForAssertion(() => Assert.Equal(2, chart.FindAll(".lyra-chart__labels--inside text").Count));
        Assert.All(chart.FindAll(".lyra-chart__labels--inside text"), label => Assert.Null(label.GetAttribute("class")));
    }

    [Fact]
    public void TheParts_CarryTheirTextAsATip_AndNoSvgTitle_SoTheBrowserDrawsNoBoxOfItsOwn()
    {
        var chart = Chart(builder =>
        {
            Child<LyraColumnSeries>(builder, 0, ("Title", "Ventes"), ("Data", Points(3, 5)));
            Child<LyraLineSeries>(builder, 10, ("Title", "Cible"), ("Data", Points(4, 6)));
            Child<LyraMarkers>(builder, 20, ("Data", Points(4, 6)));
        });

        chart.WaitForAssertion(() => Assert.NotEmpty(chart.FindAll(".lyra-chart__columns rect[data-lyra-tip]")));
        Assert.Empty(chart.FindAll("svg title"));
        Assert.False(string.IsNullOrEmpty(chart.Find("svg").GetAttribute("aria-label")));
        Assert.Null(chart.Find("svg").GetAttribute("data-lyra-tip"));
    }

    [Fact]
    public void TooltipsOff_LeavesEveryPartWithoutATip_AndKeepsTheHighlight()
    {
        var chart = Render<LyraChart>(parameters => parameters
            .Add(component => component.Label, "Ventes")
            .Add(component => component.Tooltips, false)
            .Add(component => component.ChildContent, (RenderFragment)(builder =>
            {
                Child<LyraColumnSeries>(builder, 0, ("Data", Points(3, 5)));
                Child<LyraLineSeries>(builder, 10, ("Data", Points(4, 6)));
            })));

        chart.WaitForAssertion(() => Assert.NotEmpty(chart.FindAll(".lyra-chart__columns rect")));
        Assert.Empty(chart.FindAll("[data-lyra-tip]"));
        Assert.DoesNotContain("lyra-chart--no-highlight", chart.Find("figure").GetAttribute("class"), StringComparison.Ordinal);
    }

    [Fact]
    public void TheTooltipOfASlice_WritesItsValueWithFormatValue()
    {
        var chart = Render<LyraChart>(parameters => parameters
            .Add(component => component.Label, "Origine")
            .AddChildContent<LyraPieSeries>(pie => pie
                .Add(component => component.Data, [new LyraChartSlice("Alpha", 2388.576)])
                .Add(component => component.FormatValue, value => $"{value:0} €")));

        chart.WaitForAssertion(() => Assert.Equal(LyraChartGeometry.Pair("Alpha", $"{2388.576:0} €"), chart.Find("path[data-lyra-tip]").GetAttribute("data-lyra-tip")));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void SliceGap_TakesEachSliceAwayFromItsNeighbours_AndZeroLeavesThemTouching(bool donut)
    {
        var whole = LyraChartGeometry.Arc(0, 90, 45, donut);

        Assert.Equal(whole, LyraChartGeometry.Arc(0, 90, 45, donut, 0));
        Assert.NotEqual(whole, LyraChartGeometry.Arc(0, 90, 45, donut, 4));
        Assert.Equal(LyraChartGeometry.Arc(2, 88, 45, false), LyraChartGeometry.Arc(0, 90, 45, false, 4));
    }

    [Fact]
    public void SliceGap_KeepsASmallSliceDrawn_AndASingleSliceWhole()
    {
        // 40 % off each end of a 5 degree slice, whatever the gap asks.
        Assert.Equal(LyraChartGeometry.Arc(2, 3, 45, false), LyraChartGeometry.Arc(0, 5, 45, false, 30));
        Assert.Equal(LyraChartGeometry.Arc(0, 359.999, 45, true), LyraChartGeometry.Arc(0, 359.999, 45, true, 4));
    }

    [Fact]
    public void Stylesheet_ShowsTheHoverOfThePoints_TheBars_AndTheLabelColour()
    {
        var css = StylesheetSource.Read();
        Assert.Contains(".lyra-chart__point-zone:hover .lyra-chart__point-mark { opacity: 1; }", css, StringComparison.Ordinal);
        Assert.Matches(@"polyline\.lyra-chart__point-reach \{[^}]*pointer-events: stroke;[^}]*vector-effect: non-scaling-stroke;", css);
        Assert.Contains(":is(.lyra-chart__columns, .lyra-chart__bars) :is(rect:hover, rect.lyra-chart__part--held)", css, StringComparison.Ordinal);
        Assert.Contains(":is(.lyra-chart__pie, .lyra-chart__donut) :is(path:hover, path.lyra-chart__part--held)", css, StringComparison.Ordinal);
        Assert.Matches(@"\.lyra-chart:not\(\.lyra-chart--no-highlight\) :is\(\.lyra-chart__pie, \.lyra-chart__donut\):has\(path:hover, path\.lyra-chart__part--held\) path:not\(:hover, \.lyra-chart__part--held\) \{ opacity: 0\.6; \}", css);
        Assert.Contains(".lyra-chart__labels text { pointer-events: none; }", css, StringComparison.Ordinal);
        Assert.Contains("@supports (color: oklch(from red l c h))", css, StringComparison.Ordinal);
        for (var slot = 0; slot < 8; slot++)
        {
            Assert.Contains($".lyra-chart-color-{slot} {{ --lyra-chart-part-color: var(--lyra-chart-color-{slot});", css, StringComparison.Ordinal);
        }
    }
}

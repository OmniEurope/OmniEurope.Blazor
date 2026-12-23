using System.Globalization;
using Bunit;
using LyraEuropa.Blazor.Components;
using Microsoft.AspNetCore.Components;

namespace LyraEuropa.Blazor.Tests;

/// <summary>
/// A legend entry that hides its series and shows it again (LyraLegend.AllowToggle, recette R-011):
/// the series, its decorations and its hover values leave the drawing, the value axis is computed
/// without them, and the entry says its state.
/// </summary>
public sealed class ChartLegendToggleTests : LyraBunitContext
{
    private static readonly IReadOnlyList<LyraChartPoint> Small = [new(0, 10), new(1, 20)];
    private static readonly IReadOnlyList<LyraChartPoint> Large = [new(0, 400), new(1, 500)];

    private IRenderedComponent<LyraChart> Chart(LyraLegendPlacement position, bool allowToggle = true) =>
        Render<LyraChart>(parameters => parameters
            .Add(component => component.Label, "Soldes")
            .Add(component => component.SharedTooltip, true)
            .AddChildContent(builder =>
            {
                builder.OpenComponent<LyraValueAxis>(0);
                builder.AddAttribute(1, nameof(LyraValueAxis.Automatic), true);
                builder.CloseComponent();
                builder.OpenComponent<LyraLineSeries>(2);
                builder.AddAttribute(3, nameof(LyraLineSeries.Title), "Livret");
                builder.AddAttribute(4, nameof(LyraLineSeries.ColorIndex), 0);
                builder.AddAttribute(5, nameof(LyraLineSeries.Data), Small);
                builder.CloseComponent();
                builder.OpenComponent<LyraLineSeries>(6);
                builder.AddAttribute(7, nameof(LyraLineSeries.Title), "Total");
                builder.AddAttribute(8, nameof(LyraLineSeries.ColorIndex), 1);
                builder.AddAttribute(9, nameof(LyraLineSeries.Data), Large);
                builder.CloseComponent();
                builder.OpenComponent<LyraMarkers>(10);
                builder.AddAttribute(11, nameof(LyraMarkers.ColorIndex), 1);
                builder.AddAttribute(12, nameof(LyraMarkers.Data), Large);
                builder.CloseComponent();
                builder.OpenComponent<LyraSeriesDataLabels>(13);
                builder.AddAttribute(14, nameof(LyraSeriesDataLabels.Data), Large);
                builder.CloseComponent();
                builder.OpenComponent<LyraLegend>(15);
                builder.AddAttribute(16, nameof(LyraLegend.Placement), position);
                builder.AddAttribute(17, nameof(LyraLegend.AllowToggle), allowToggle);
                builder.CloseComponent();
            }));

    private static double TopTick(IRenderedComponent<LyraChart> chart) =>
        chart.FindAll(".lyra-chart__axis--value text")
            .Select(text => double.Parse(text.TextContent.Replace(" ", string.Empty, StringComparison.Ordinal).Replace(" ", string.Empty, StringComparison.Ordinal), NumberStyles.Number, CultureInfo.CurrentCulture))
            .Max();

    [Fact]
    public void ABottomEntry_IsAPressedButton_ThatHidesItsSeriesAndItsDecorations_ThenShowsThemAgain()
    {
        var chart = Chart(LyraLegendPlacement.Bottom);
        chart.WaitForAssertion(() => Assert.Equal(2, chart.FindAll("button.lyra-chart__legend-toggle").Count));
        var total = chart.FindAll("button.lyra-chart__legend-toggle")[1];
        Assert.Equal("true", total.GetAttribute("aria-pressed"));
        Assert.Equal(2, chart.FindAll("polyline").Count);
        Assert.Single(chart.FindAll(".lyra-chart__markers"));
        Assert.Single(chart.FindAll(".lyra-chart__labels"));
        Assert.True(TopTick(chart) >= 500);

        total.Click();

        chart.WaitForAssertion(() =>
        {
            Assert.Single(chart.FindAll("polyline"));
            Assert.Empty(chart.FindAll(".lyra-chart__markers"));
            Assert.Empty(chart.FindAll(".lyra-chart__labels"));
            var entry = chart.FindAll("button.lyra-chart__legend-toggle")[1];
            Assert.Equal("false", entry.GetAttribute("aria-pressed"));
            Assert.Contains("lyra-chart__legend-item--hidden", entry.ParentElement!.ClassList);
            Assert.True(TopTick(chart) < 100);
            Assert.All(chart.FindAll(".lyra-chart__hover-band"), title => Assert.DoesNotContain("Total", title.GetAttribute("data-lyra-tip")!, StringComparison.Ordinal));
        });

        chart.FindAll("button.lyra-chart__legend-toggle")[1].Click();

        chart.WaitForAssertion(() =>
        {
            Assert.Equal(2, chart.FindAll("polyline").Count);
            Assert.Single(chart.FindAll(".lyra-chart__markers"));
            Assert.Equal("true", chart.FindAll("button.lyra-chart__legend-toggle")[1].GetAttribute("aria-pressed"));
        });
    }

    [Fact]
    public void ARightEntry_AnswersThePointer_InsideTheDrawing()
    {
        var chart = Chart(LyraLegendPlacement.Right);
        chart.WaitForAssertion(() => Assert.Equal(2, chart.FindAll("g.lyra-chart__legend-entry--toggle").Count));
        // A button of the keyboard too (audit of 2026-10-07, RCL-003): one tab stop each, pressed while
        // its series shows, and marked for the page keys that turn Enter and Space into a click.
        Assert.All(chart.FindAll("g.lyra-chart__legend-entry--toggle"), entry =>
        {
            Assert.Equal("button", entry.GetAttribute("role"));
            Assert.Equal("0", entry.GetAttribute("tabindex"));
            Assert.Equal("true", entry.GetAttribute("aria-pressed"));
            Assert.True(entry.HasAttribute("data-lyra-key-button"));
        });
        Assert.Equal("Livret", chart.FindAll("g.lyra-chart__legend-entry--toggle")[0].GetAttribute("aria-label"));

        chart.FindAll("g.lyra-chart__legend-entry--toggle")[0].Click();

        chart.WaitForAssertion(() =>
        {
            Assert.Single(chart.FindAll("polyline"));
            Assert.Contains("lyra-chart__legend-entry--hidden", chart.FindAll("g.lyra-chart__legend-entry")[0].ClassList);
            Assert.Equal("false", chart.FindAll("g.lyra-chart__legend-entry")[0].GetAttribute("aria-pressed"));
        });
    }

    [Theory]
    [InlineData(LyraLegendPlacement.Right, true, "group")]
    [InlineData(LyraLegendPlacement.Right, false, "img")]
    [InlineData(LyraLegendPlacement.Bottom, true, "img")]
    [InlineData(LyraLegendPlacement.Top, true, "img")]
    public void TheDrawing_IsAGroupOnlyWhenItHoldsAToggle(LyraLegendPlacement position, bool allowToggle, string role)
    {
        // An image's children are presentational: a toggle inside it is an interactive element nested in
        // another (axe nested-interactive, request of a client application of 2026-11-17). Below or above,
        // the toggles are HTML buttons outside the drawing, which stays an image.
        var chart = Chart(position, allowToggle);

        chart.WaitForAssertion(() => Assert.Equal(role, chart.Find(".lyra-chart__svg").GetAttribute("role")));
        Assert.Equal(chart.Find(".lyra-chart__svg").GetAttribute("aria-label"), chart.Instance.Label);
    }

    [Fact]
    public void WithoutToggle_TheLegendStaysAPlainKey()
    {
        var chart = Chart(LyraLegendPlacement.Bottom, allowToggle: false);

        chart.WaitForAssertion(() => Assert.Equal(2, chart.FindAll("ul.lyra-chart__legend--below li").Count));
        Assert.Empty(chart.FindAll("button.lyra-chart__legend-toggle"));
    }

    [Fact]
    public void ATopEntry_HidesItsSeries_AndSaysItIsNoLongerPressed()
    {
        var chart = Chart(LyraLegendPlacement.Top);
        chart.WaitForAssertion(() => Assert.Equal(2, chart.FindAll("ul.lyra-chart__legend--above button.lyra-chart__legend-toggle").Count));

        chart.FindAll("button.lyra-chart__legend-toggle")[0].Click();

        chart.WaitForAssertion(() =>
        {
            Assert.Single(chart.FindAll("polyline"));
            Assert.Equal("false", chart.FindAll("button.lyra-chart__legend-toggle")[0].GetAttribute("aria-pressed"));
            Assert.Equal("true", chart.FindAll("button.lyra-chart__legend-toggle")[1].GetAttribute("aria-pressed"));
        });
    }

    [Fact]
    public void ATopLegendWithoutToggle_IsAPlainKeyAboveTheDrawing()
    {
        var chart = Chart(LyraLegendPlacement.Top, allowToggle: false);

        chart.WaitForAssertion(() => Assert.Equal(2, chart.FindAll("ul.lyra-chart__legend--above li").Count));
        Assert.Empty(chart.FindAll("button.lyra-chart__legend-toggle"));
        Assert.All(chart.FindAll("ul.lyra-chart__legend--above li"), item => Assert.NotNull(item.QuerySelector("span.lyra-chart__swatch")));
    }

    [Fact]
    public void AnAreaAndAColumnSeries_LeaveTheDrawing_WhenTheirEntryHidesThem()
    {
        var chart = Render<LyraChart>(parameters => parameters
            .Add(component => component.Label, "Stock")
            .AddChildContent(builder =>
            {
                builder.OpenComponent<LyraValueAxis>(0);
                builder.AddAttribute(1, nameof(LyraValueAxis.Automatic), true);
                builder.CloseComponent();
                builder.OpenComponent<LyraAreaSeries>(2);
                builder.AddAttribute(3, nameof(LyraAreaSeries.Title), "Entrées");
                builder.AddAttribute(4, nameof(LyraAreaSeries.ColorIndex), 0);
                builder.AddAttribute(5, nameof(LyraAreaSeries.Data), Small);
                builder.CloseComponent();
                builder.OpenComponent<LyraColumnSeries>(6);
                builder.AddAttribute(7, nameof(LyraColumnSeries.Title), "Sorties");
                builder.AddAttribute(8, nameof(LyraColumnSeries.ColorIndex), 1);
                builder.AddAttribute(9, nameof(LyraColumnSeries.Data), Large);
                builder.CloseComponent();
                builder.OpenComponent<LyraLegend>(10);
                builder.AddAttribute(11, nameof(LyraLegend.Placement), LyraLegendPlacement.Bottom);
                builder.CloseComponent();
            }));
        chart.WaitForAssertion(() => Assert.Equal(2, chart.FindAll("button.lyra-chart__legend-toggle").Count));
        Assert.Single(chart.FindAll("polygon.lyra-chart__area"));
        Assert.Single(chart.FindAll("g.lyra-chart__columns"));

        chart.FindAll("button.lyra-chart__legend-toggle")[0].Click();
        chart.FindAll("button.lyra-chart__legend-toggle")[1].Click();

        chart.WaitForAssertion(() =>
        {
            Assert.Empty(chart.FindAll("polygon.lyra-chart__area"));
            Assert.Empty(chart.FindAll("g.lyra-chart__columns"));
            Assert.All(chart.FindAll("button.lyra-chart__legend-toggle"), button => Assert.Equal("false", button.GetAttribute("aria-pressed")));
        });
    }

    [Theory]
    [InlineData(LyraLegendPlacement.Bottom, "below")]
    [InlineData(LyraLegendPlacement.Top, "above")]
    public void PieSlices_NeverToggle(LyraLegendPlacement position, string side)
    {
        var chart = Render<LyraChart>(parameters => parameters
            .Add(component => component.Label, "Parts")
            .AddChildContent(builder =>
            {
                builder.OpenComponent<LyraPieSeries>(0);
                builder.AddAttribute(1, nameof(LyraPieSeries.Data), (IReadOnlyList<LyraChartSlice>)[new("A", 1), new("B", 2)]);
                builder.CloseComponent();
                builder.OpenComponent<LyraLegend>(2);
                builder.AddAttribute(3, nameof(LyraLegend.Placement), position);
                builder.CloseComponent();
            }));

        chart.WaitForAssertion(() => Assert.Equal(2, chart.FindAll($"ul.lyra-chart__legend--{side} li").Count));
        Assert.Empty(chart.FindAll("button.lyra-chart__legend-toggle"));
    }
}

using System.Globalization;
using Bunit;
using Microsoft.AspNetCore.Components;
using LyraEuropa.Blazor.Components;

namespace LyraEuropa.Blazor.Tests;

/// <summary>
/// <see cref="LyraPieSeries.InsideLabels"/>: the name of each slice written on it, centred on the ring of a
/// donut or inside the slice of a disc, hidden for a slice too thin to hold it, off by default. The black or
/// white of the text is a stylesheet rule, measured in a browser (eng/scripts-probe), not here.
/// </summary>
public sealed class PieInsideLabelsTests : LyraBunitContext
{
    private static readonly IReadOnlyList<LyraChartSlice> Grades =
        [new("A", 14), new("B", 10), new("C", 6), new("D", 3), new("E", 2), new("F", 0.2)];

    private static double Number(AngleSharp.Dom.IElement element, string attribute) =>
        double.Parse(element.GetAttribute(attribute)!, CultureInfo.InvariantCulture);

    private IRenderedComponent<LyraChart> Pie(IReadOnlyList<LyraChartSlice> slices, bool donut = true, double gap = 0, LyraPieLabels inside = LyraPieLabels.None, LyraPieLabels outside = LyraPieLabels.None) =>
        Render<LyraChart>(parameters => parameters
            .Add(component => component.Label, "Grades")
            .Add(component => component.ChildContent, (RenderFragment)(builder =>
            {
                builder.OpenComponent<LyraPieSeries>(0);
                builder.AddComponentParameter(1, nameof(LyraPieSeries.Data), slices);
                builder.AddComponentParameter(2, nameof(LyraPieSeries.Donut), donut);
                builder.AddComponentParameter(3, nameof(LyraPieSeries.SliceGap), gap);
                builder.AddComponentParameter(4, nameof(LyraPieSeries.InsideLabels), inside);
                builder.AddComponentParameter(5, nameof(LyraPieSeries.OutsideLabels), outside);
                builder.CloseComponent();
            })));

    [Fact]
    public void ByDefault_NoTextIsWrittenInTheSlices()
    {
        var chart = Pie(Grades);

        Assert.Empty(chart.FindAll(".lyra-chart__pie-inside"));
        Assert.Empty(chart.FindAll(".lyra-chart__pie-inside text"));
    }

    [Fact]
    public void Donut_WritesTheNameOfEachSliceThatHoldsIt_CentredOnTheRing_InTheColourClassOfItsSlice()
    {
        var chart = Pie(Grades, gap: 3, inside: LyraPieLabels.Name);

        var texts = chart.FindAll(".lyra-chart__pie-inside text");
        Assert.Equal(["A", "B", "C", "D", "E"], texts.Select(text => text.TextContent));
        Assert.Equal(["lyra-chart-color-0", "lyra-chart-color-1", "lyra-chart-color-2", "lyra-chart-color-3", "lyra-chart-color-4"], texts.Select(text => text.GetAttribute("class")));
        Assert.All(texts, text =>
        {
            var distance = Math.Sqrt(Math.Pow(Number(text, "x") - 50, 2) + Math.Pow(Number(text, "y") - 50, 2));
            // The ring runs from 0.58 to 1 of the 42 radius: its middle is at 0.79.
            Assert.Equal(42 * 0.79, distance, 2);
            Assert.Equal("middle", text.GetAttribute("text-anchor"));
            Assert.Equal("central", text.GetAttribute("dominant-baseline"));
            Assert.InRange(Number(text, "font-size"), 3, 6);
        });
    }

    [Fact]
    public void ASliceTooThinToHoldItsText_IsLeftWithoutOne_ItsValueStaysInTheTooltipAndTheDataTable()
    {
        var chart = Pie(Grades, gap: 3, inside: LyraPieLabels.Name);

        Assert.Equal(6, chart.FindAll(".lyra-chart__donut path").Count);
        Assert.Equal(5, chart.FindAll(".lyra-chart__pie-inside text").Count);
        Assert.Contains("F", chart.FindAll(".lyra-chart__donut path")[5].GetAttribute("data-lyra-tip"), StringComparison.Ordinal);
        Assert.Contains(chart.FindAll(".lyra-chart__tables td, .lyra-chart__data td"), cell => cell.TextContent.Contains("0.2", StringComparison.Ordinal) || cell.TextContent.Contains("0,2", StringComparison.Ordinal));
    }

    [Fact]
    public void TheGap_TakesFromTheRoomOfAText_ASliceTheGapLeavesTooNarrowLosesIt()
    {
        IReadOnlyList<LyraChartSlice> slices = [new("A", 90), new("Wide label", 4), new("B", 6)];

        var touching = Pie(slices, donut: true, gap: 0, inside: LyraPieLabels.Name);
        var apart = Pie(slices, donut: true, gap: 12, inside: LyraPieLabels.Name);

        Assert.True(apart.FindAll(".lyra-chart__pie-inside text").Count < touching.FindAll(".lyra-chart__pie-inside text").Count);
        Assert.Contains(touching.FindAll(".lyra-chart__pie-inside text"), text => text.TextContent == "B");
    }

    [Fact]
    public void Disc_WritesTheTextInsideTheSlice_NearerTheRimThanTheCentre()
    {
        var chart = Pie([new("A", 1), new("B", 1)], donut: false, inside: LyraPieLabels.Name);

        var texts = chart.FindAll(".lyra-chart__pie-inside text");
        Assert.Equal(2, texts.Count);
        Assert.All(texts, text => Assert.Equal(42 * 0.62, Math.Sqrt(Math.Pow(Number(text, "x") - 50, 2) + Math.Pow(Number(text, "y") - 50, 2)), 2));
    }

    [Theory]
    [InlineData(LyraPieLabels.Name, "A")]
    [InlineData(LyraPieLabels.NameAndPercent, "A 50")]
    [InlineData(LyraPieLabels.NameAndValue, "A 1")]
    public void TheText_FollowsTheLabelsAsked_LikeTheOutsideLabels(LyraPieLabels labels, string expected)
    {
        var chart = Pie([new("A", 1), new("B", 1)], donut: false, inside: labels);

        Assert.StartsWith(expected, chart.FindAll(".lyra-chart__pie-inside text")[0].TextContent, StringComparison.Ordinal);
    }

    [Fact]
    public void ASingleSlice_KeepsItsWholeRing_AndItsText()
    {
        var chart = Pie([new("A", 5)], inside: LyraPieLabels.Name);

        Assert.Equal("A", Assert.Single(chart.FindAll(".lyra-chart__pie-inside text")).TextContent);
    }

    [Fact]
    public void WithOutsideLabels_BothAreWritten_TheDiscShrunkForTheOutsideOnesAndTheInsideOnesFollowIt()
    {
        var chart = Pie(Grades, inside: LyraPieLabels.Name, outside: LyraPieLabels.Name);

        Assert.Equal(6, chart.FindAll(".lyra-chart__pie-labels text").Count);
        var inside = chart.FindAll(".lyra-chart__pie-inside text");
        Assert.NotEmpty(inside);
        var radius = Math.Sqrt(Math.Pow(Number(inside[0], "x") - 50, 2) + Math.Pow(Number(inside[0], "y") - 50, 2)) / 0.79;
        Assert.True(radius < 42);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ATextTheGapReachesOnlyAtTheStartOfItsSlice_IsNotWritten(bool donut)
    {
        // The upper left corner of the text, the first one looked at, stays in the slice but enters the wider gap.
        Assert.Single(PieInsideLabelLayout.Place(["A"], [0, 20], 42, donut, 4));
        Assert.Empty(PieInsideLabelLayout.Place(["A"], [0, 20], 42, donut, 10));
    }

    [Fact]
    public void TheLayout_PlacesNothingForAnEmptyText_AndKeepsTheTextsThatFit()
    {
        var labels = PieInsideLabelLayout.Place(["", "A"], [0, 180, 359.999], 42, true, 0);

        Assert.Equal(1, Assert.Single(labels).Index);
    }
}

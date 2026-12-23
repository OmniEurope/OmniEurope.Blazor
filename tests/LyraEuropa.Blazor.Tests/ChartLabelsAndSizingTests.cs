using System.Globalization;
using Bunit;
using LyraEuropa.Blazor.Components;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.JSInterop;

namespace LyraEuropa.Blazor.Tests;

/// <summary>
/// Requests of a client application's recette (R1-12 to R1-16): data labels that would overlap are
/// masked as the category axis thins its labels, the range navigator is graduated, a pie writes its
/// labels outside, the chart keeps a minimum width, and the stat tile keeps its label on one line.
/// What only a browser measures (the grip of the handles, the fitted label, the scroll) is proved by
/// the scripts probe (eng/scripts-probe/requests.mjs).
/// </summary>
public sealed class ChartLabelsAndSizingTests : LyraBunitContext
{
    private static readonly string[] Months =
        [.. Enumerable.Range(0, 36).Select(month => new DateOnly(2024, 1, 1).AddMonths(month).ToString("MMM yyyy", CultureInfo.InvariantCulture))];

    private static IReadOnlyList<LyraChartPoint> Points(int count, double value = 123456.78) =>
        [.. Enumerable.Range(0, count).Select(index => new LyraChartPoint(index + 1, value + index))];

    private static DataLabelThinning.Box? At(double left, double width = 10) => new DataLabelThinning.Box(left, left + width, 0, 3);

    [Fact]
    public void Thinning_MasksALabelThatOverlapsThePreviousOneKept()
    {
        var visible = DataLabelThinning.Keep([At(0), At(5), At(11), At(16), At(22)]);

        Assert.Equal([true, false, true, false, true], visible);
    }

    [Fact]
    public void Thinning_AlwaysKeepsTheLast_AndMasksTheKeptOneBeforeItWhenTheyOverlap()
    {
        // Kept: 0, 11; the last (at 15) overlaps 11, so 11 gives way and the last is drawn.
        var visible = DataLabelThinning.Keep([At(0), At(11), At(15)]);

        Assert.Equal([true, false, true], visible);
    }

    [Fact]
    public void Thinning_LeavesLabelsAtDifferentHeightsAlone_AndIgnoresPointsOutOfTheRange()
    {
        var high = new DataLabelThinning.Box(5, 15, 20, 23);
        var visible = DataLabelThinning.Keep([At(0), high, null, At(30)]);

        Assert.Equal([true, true, true, true], visible);
    }

    [Fact]
    public void DataLabels_OfManyPoints_DoNotOverlap_TheLastIsKept_AndAMaskedValueIsReadOnHover()
    {
        var data = Points(36);
        var chart = RenderChart(builder =>
        {
            builder.OpenComponent<LyraCategoryAxis>(0);
            builder.AddComponentParameter(1, nameof(LyraCategoryAxis.Labels), Months);
            builder.CloseComponent();
            builder.OpenComponent<LyraLineSeries>(2);
            builder.AddComponentParameter(3, nameof(LyraLineSeries.Data), data);
            builder.CloseComponent();
            builder.OpenComponent<LyraSeriesDataLabels>(4);
            builder.AddComponentParameter(5, nameof(LyraSeriesDataLabels.Data), data);
            builder.CloseComponent();
        });

        var texts = chart.FindAll(".lyra-chart__labels text");
        var hits = chart.FindAll(".lyra-chart__labels .lyra-chart__label-hit");
        Assert.InRange(texts.Count, 2, 35);
        Assert.Equal(36, texts.Count + hits.Count);
        Assert.Equal(LyraChartGeometry.Display(data[^1].Y), texts[^1].TextContent);

        // No two labels drawn overlap: each starts after the end of the previous one (their x, centred, and
        // their estimated width, the estimate the component uses).
        var extents = texts
            .Select(text => (X: double.Parse(text.GetAttribute("x")!, CultureInfo.InvariantCulture), Width: text.TextContent.Length * 1.7, Anchor: text.GetAttribute("text-anchor")))
            .Select(label => label.Anchor switch
            {
                "middle" => (Left: label.X - (label.Width / 2), Right: label.X + (label.Width / 2)),
                "end" => (Left: label.X - label.Width, Right: label.X),
                _ => (Left: label.X, Right: label.X + label.Width)
            })
            .ToArray();
        for (var index = 1; index < extents.Length; index++)
        {
            Assert.True(extents[index].Left >= extents[index - 1].Right, $"Label {index} overlaps the previous one.");
        }

        Assert.All(hits, hit => Assert.False(string.IsNullOrWhiteSpace(hit.GetAttribute("data-lyra-tip"))));
    }

    [Fact]
    public void RangeNavigator_IsGraduated_ThinnedLikeTheCategoryAxis_FirstAndLastKept()
    {
        var data = Points(36, 10);
        var chart = RenderChart(builder =>
        {
            builder.OpenComponent<LyraCategoryAxis>(0);
            builder.AddComponentParameter(1, nameof(LyraCategoryAxis.Labels), Months);
            builder.CloseComponent();
            builder.OpenComponent<LyraColumnSeries>(2);
            builder.AddComponentParameter(3, nameof(LyraColumnSeries.Data), data);
            builder.CloseComponent();
        }, footer: builder =>
        {
            builder.OpenComponent<LyraRangeNavigator>(0);
            builder.CloseComponent();
        });

        var ticks = chart.FindAll(".lyra-range-navigator__ticks text").Select(text => text.TextContent).ToArray();
        Assert.InRange(ticks.Length, 3, 35);
        Assert.Equal(Months[0], ticks[0]);
        Assert.Equal(Months[^1], ticks[^1]);

        // Regular: the same step between every graduation but the last.
        var indexes = ticks.Select(tick => Array.IndexOf(Months, tick)).ToArray();
        var steps = indexes.Zip(indexes.Skip(1), (left, right) => right - left).ToArray();
        Assert.All(steps[..^1], step => Assert.Equal(steps[0], step));
        Assert.Equal(ticks.Length, chart.FindAll(".lyra-range-navigator__ticks line").Count);
    }

    [Theory]
    [InlineData(LyraPieLabels.Name, "Belgique")]
    [InlineData(LyraPieLabels.NameAndPercent, "Belgique 50")]
    [InlineData(LyraPieLabels.NameAndValue, "Belgique 6")]
    public void Pie_OutsideLabels_WriteEachSliceBesideTheDisc_JoinedByALeaderLine(LyraPieLabels labels, string first)
    {
        IReadOnlyList<LyraChartSlice> slices =
        [
            new("Belgique", 6), new("France", 2), new("Luxembourg", 1), new("Pays-Bas", 1), new("Allemagne", 1), new("Espagne", 1)
        ];
        var chart = RenderChart(builder =>
        {
            builder.OpenComponent<LyraPieSeries>(0);
            builder.AddComponentParameter(1, nameof(LyraPieSeries.Data), slices);
            builder.AddComponentParameter(2, nameof(LyraPieSeries.OutsideLabels), labels);
            builder.CloseComponent();
        }, aspectRatio: 1.6);

        var texts = chart.FindAll(".lyra-chart__pie-labels text");
        Assert.Equal(slices.Count, texts.Count);
        Assert.Equal(slices.Count, chart.FindAll(".lyra-chart__pie-labels polyline").Count);
        Assert.StartsWith(first, texts[0].TextContent, StringComparison.Ordinal);

        // Each side stacked: the labels of one side are at least a line apart, inside the drawing.
        foreach (var side in texts.GroupBy(text => text.GetAttribute("text-anchor") == "end"))
        {
            var heights = side.Select(text => double.Parse(text.GetAttribute("y")!, CultureInfo.InvariantCulture)).Order().ToArray();
            Assert.All(heights, height => Assert.InRange(height, 3, 99));
            for (var index = 1; index < heights.Length; index++)
            {
                Assert.True(heights[index] - heights[index - 1] >= 3.75 - 0.001, $"Two labels of one side are {heights[index] - heights[index - 1]} apart.");
            }
        }
    }

    [Fact]
    public void Pie_WithoutOutsideLabels_KeepsItsFullDiscAndWritesNoLabel()
    {
        IReadOnlyList<LyraChartSlice> slices = [new("A", 1), new("B", 1)];
        var chart = RenderChart(builder =>
        {
            builder.OpenComponent<LyraPieSeries>(0);
            builder.AddComponentParameter(1, nameof(LyraPieSeries.Data), slices);
            builder.CloseComponent();
        });

        Assert.Empty(chart.FindAll(".lyra-chart__pie-labels"));
        Assert.Equal(LyraChartGeometry.Arc(0, 179.9995, 42, false), chart.Find(".lyra-chart__pie path").GetAttribute("d"));
    }

    [Fact]
    public void PieLabelStack_PushesCrowdedLabelsApart_AndBackUpAtTheBottom()
    {
        var heights = PieLabelLayout.Stack([50, 50, 50, 98, 98]);

        for (var index = 1; index < heights.Length; index++)
        {
            Assert.True(heights[index] - heights[index - 1] >= 3.75 - 0.001);
        }

        Assert.True(heights[^1] <= 99);
    }

    [Theory]
    [InlineData(1, LyraChartMinWidth.Auto, "lyra-chart--min-small")]
    [InlineData(1.6, LyraChartMinWidth.Auto, "lyra-chart--min-medium")]
    [InlineData(2, LyraChartMinWidth.Auto, "lyra-chart--min-large")]
    [InlineData(3, LyraChartMinWidth.Auto, "lyra-chart--min-xlarge")]
    [InlineData(4, LyraChartMinWidth.Auto, "lyra-chart--min-widest")]
    [InlineData(4, LyraChartMinWidth.None, null)]
    public void Chart_MinWidth_ComesFromItsShape_OrIsTheOneGiven(double aspectRatio, LyraChartMinWidth minWidth, string? expected)
    {
        var chart = Render<LyraChart>(parameters => parameters
            .Add(component => component.Label, "Soldes")
            .Add(component => component.AspectRatio, aspectRatio)
            .Add(component => component.MinWidth, minWidth));

        var classes = chart.Find("figure.lyra-chart").ClassList.Where(name => name.StartsWith("lyra-chart--min-", StringComparison.Ordinal)).ToArray();
        if (expected is null) Assert.Empty(classes);
        else Assert.Equal([expected], classes);
    }

    [Fact]
    public void Chart_MinWidth_IsNoneByDefault()
    {
        var chart = Render<LyraChart>(parameters => parameters
            .Add(component => component.Label, "Soldes")
            .Add(component => component.AspectRatio, 4));

        Assert.Equal(LyraChartMinWidth.None, chart.Instance.MinWidth);
        Assert.DoesNotContain(chart.Find("figure.lyra-chart").ClassList, name => name.StartsWith("lyra-chart--min-", StringComparison.Ordinal));
    }

    [Fact]
    public void StatTile_AttachesTheScriptThatKeepsItsLabelOnOneLine()
    {
        var module = JSInterop.SetupModule(LyraModules.StatTile);

        var tile = Render<LyraStatTile>(parameters => parameters
            .Add(component => component.Value, "1 284 €")
            .Add(component => component.Title, "Plus-value des placements"));

        tile.WaitForAssertion(() => Assert.Single(module.Invocations["attach"]));
        Assert.Equal("Plus-value des placements", tile.Find(".lyra-stat-tile__label").TextContent);
    }

    [Fact]
    public async Task StatTile_AttachesOnce_AndDetachesItsScriptWhenDisposed()
    {
        var runtime = new ManualJSRuntime();
        Services.AddSingleton<IJSRuntime>(runtime);
        var tile = Render<LyraStatTile>(parameters => parameters.Add(component => component.Title, "Jetons"));
        tile.WaitForAssertion(() => Assert.Equal(["attach"], runtime.Module.Calls));

        tile.Render(parameters => parameters.Add(component => component.Value, "12,4 k"));
        await tile.Instance.DisposeAsync();

        Assert.Equal(["attach", "detach"], runtime.Module.Calls);
        Assert.True(runtime.Module.Disposal.Task.IsCompleted);
    }

    [Fact]
    public async Task StatTile_WhenOnClickComesAndGoes_FollowsTheElementDrawn()
    {
        var module = JSInterop.SetupModule(LyraModules.StatTile);
        var tile = Render<LyraStatTile>(parameters => parameters.Add(component => component.Title, "Jetons"));
        tile.WaitForAssertion(() => Assert.Single(module.Invocations["attach"]));
        var block = module.Invocations["attach"][0].Arguments[0];

        // A button now: the block is left and the button followed; a render that keeps it attaches nothing.
        tile.Render(parameters => parameters.Add(component => component.OnClick, () => { }));
        tile.WaitForAssertion(() => Assert.Equal(2, module.Invocations["attach"].Count));
        tile.Render(parameters => parameters.Add(component => component.Value, "12,4 k"));
        Assert.Equal(2, module.Invocations["attach"].Count);
        Assert.Equal(block, Assert.Single(module.Invocations["detach"]).Arguments[0]);
        var button = module.Invocations["attach"][1].Arguments[0];
        Assert.NotEqual(block, button);
        Assert.NotNull(tile.Find("button.lyra-stat-tile"));

        await tile.Instance.DisposeAsync();
        Assert.Equal(button, module.Invocations["detach"][1].Arguments[0]);
    }

    [Fact]
    public async Task StatTile_DisposedBeforeItsScriptLoads_ReleasesTheModuleWithoutAttaching()
    {
        var runtime = this.InstallHeldImports();
        var tile = Render<LyraStatTile>(parameters => parameters.Add(component => component.Title, "Jetons"));

        await tile.Instance.DisposeAsync();

        await runtime.ReleasedWithoutAttachingAsync(TimeSpan.FromSeconds(5));
    }

    [Fact]
    public async Task StatTile_ImportedOnALostCircuit_IsQuiet()
    {
        var lost = new ManualJSRuntime { ImportFailure = new JSDisconnectedException("perdu") };
        Services.AddSingleton<IJSRuntime>(lost);
        var tile = Render<LyraStatTile>(parameters => parameters.Add(component => component.Title, "Jetons"));
        await tile.Instance.DisposeAsync();

        Assert.Empty(lost.Module.Calls);
        Assert.Equal("Jetons", tile.Find(".lyra-stat-tile__label").TextContent);
    }

    [Fact]
    public async Task StatTile_DetachedOnALostCircuit_IsQuiet()
    {
        var detached = new ManualJSRuntime();
        detached.Module.CallFailures["detach"] = new JSDisconnectedException("perdu");
        Services.AddSingleton<IJSRuntime>(detached);
        var second = Render<LyraStatTile>(parameters => parameters.Add(component => component.Title, "Jetons"));
        second.WaitForAssertion(() => Assert.Equal(["attach"], detached.Module.Calls));

        await second.Instance.DisposeAsync();

        Assert.Equal(["attach", "detach"], detached.Module.Calls);
    }

    [Fact]
    public void Thinning_WithoutAnyBox_DrawsEveryLabel() =>
        Assert.Equal([true, true], DataLabelThinning.Keep([null, null]));

    [Fact]
    public void Thinning_KeepsTheLastBox_BeforePointsOutOfTheRange_EvenWhenEveryOtherGivesWay()
    {
        // The last box is the second one (the third point is out of the range): the first gives way to it.
        var visible = DataLabelThinning.Keep([At(0), At(5), null]);

        Assert.Equal([false, true, true], visible);
    }

    [Theory]
    [InlineData("middle", "hanging", 7, 20)]
    [InlineData("end", "central", 4, 18.5)]
    [InlineData(null, null, 10, 17)]
    public void Thinning_BoxOf_FollowsTheAnchorAndTheBaseline(string? anchor, string? baseline, double left, double top)
    {
        var box = DataLabelThinning.BoxOf(10, 20, anchor, baseline, 6, 3);

        Assert.Equal(new DataLabelThinning.Box(left, left + 6, top, top + 3), box);
    }

    [Fact]
    public void DataLabels_Inside_OnAVerticalChart_HangUnderTheTopOfEachColumn()
    {
        IReadOnlyList<LyraChartPoint> data = [new(0, 10), new(1, 20), new(2, 30)];
        var chart = RenderChart(builder =>
        {
            builder.OpenComponent<LyraColumnSeries>(0);
            builder.AddComponentParameter(1, nameof(LyraColumnSeries.Data), data);
            builder.CloseComponent();
            builder.OpenComponent<LyraSeriesDataLabels>(2);
            builder.AddComponentParameter(3, nameof(LyraSeriesDataLabels.Data), data);
            builder.AddComponentParameter(4, nameof(LyraSeriesDataLabels.Inside), true);
            builder.CloseComponent();
        });

        chart.WaitForAssertion(() =>
        {
            var columns = chart.FindAll(".lyra-chart__columns rect");
            var labels = chart.FindAll(".lyra-chart__labels--inside text");
            Assert.Equal(3, labels.Count);
            for (var index = 0; index < labels.Count; index++)
            {
                Assert.Equal("hanging", labels[index].GetAttribute("dominant-baseline"));
                Assert.Equal("middle", labels[index].GetAttribute("text-anchor"));
                var top = double.Parse(columns[index].GetAttribute("y")!, CultureInfo.InvariantCulture);
                Assert.Equal(top + 1.5, double.Parse(labels[index].GetAttribute("y")!, CultureInfo.InvariantCulture), 3);
            }
        });
    }

    [Fact]
    public void Chart_WithAnId_NamesTheClipOfItsRangeAfterIt()
    {
        var chart = Render<LyraChart>(parameters => parameters
            .Add(component => component.Id, "soldes")
            .Add(component => component.Label, "Soldes")
            .Add(component => component.ChildContent, builder =>
            {
                builder.OpenComponent<LyraColumnSeries>(0);
                builder.AddComponentParameter(1, nameof(LyraColumnSeries.Data), Points(6, 10));
                builder.CloseComponent();
            })
            .Add(component => component.FooterContent, builder =>
            {
                builder.OpenComponent<LyraRangeNavigator>(0);
                builder.AddComponentParameter(1, nameof(LyraRangeNavigator.RangeStart), (int?)2);
                builder.CloseComponent();
            }));

        chart.WaitForAssertion(() =>
        {
            Assert.Equal("soldes-clip", chart.Find("clipPath").GetAttribute("id"));
            Assert.Equal("url(#soldes-clip)", chart.Find(".lyra-chart__parts").GetAttribute("clip-path"));
        });
    }

    [Fact]
    public void Pie_OutsideAChart_LaysOutItsLabels_AndShortensOneTooLong_KeepingItWholeOnHover()
    {
        const string Long = "Une étiquette bien trop longue pour tenir à côté du disque";
        IReadOnlyList<LyraChartSlice> slices = [new(Long, 1), new("B", 1)];

        var pie = Render<LyraPieSeries>(parameters => parameters
            .Add(component => component.Data, slices)
            .Add(component => component.OutsideLabels, LyraPieLabels.Name));

        var texts = pie.FindAll(".lyra-chart__pie-labels text");
        Assert.Equal(2, texts.Count);
        Assert.EndsWith("…", texts[0].FirstChild!.TextContent, StringComparison.Ordinal);
        Assert.StartsWith("Une étiquett", texts[0].FirstChild!.TextContent, StringComparison.Ordinal);
        Assert.Equal(Long, texts[0].GetAttribute("data-lyra-tip"));
        Assert.Equal("B", texts[1].TextContent);
        Assert.Null(texts[1].GetAttribute("data-lyra-tip"));
    }

    [Fact]
    public void PieLabelRadius_WithoutLabels_LeavesRoomForTheLeaderLinesOnly() =>
        Assert.Equal(PieLabelLayout.Radius([string.Empty], 50), PieLabelLayout.Radius([], 50));

    private IRenderedComponent<LyraChart> RenderChart(RenderFragment parts, RenderFragment? footer = null, double aspectRatio = 4) =>
        Render<LyraChart>(parameters =>
        {
            parameters
                .Add(component => component.Label, "Soldes")
                .Add(component => component.AspectRatio, aspectRatio)
                .Add(component => component.ChildContent, parts);
            if (footer is not null) parameters.Add(component => component.FooterContent, footer);
        });
}

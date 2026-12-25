using System.Globalization;
using Bunit;
using LyraEuropa.Blazor.Components;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;

namespace LyraEuropa.Blazor.Tests;

/// <summary>
/// The text of a drawing is sized in the units of its view box, so it shrank with the card: 4.6px on a phone. Once the
/// page has measured a drawing, its text is never shown under 12 CSS pixels, and the layout makes room for it. The
/// measure comes in the way the chart script sends it: the callback of the reference given to <c>attach</c>.
/// </summary>
public sealed class ChartTextSizeTests : LyraBunitContext
{
    private const double Minimum = 12;

    private static readonly string[] Days = [.. Enumerable.Range(1, 30).Select(day => $"{day:00}/03")];

    private readonly BunitJSModuleInterop _script;

    public ChartTextSizeTests()
    {
        _script = JSInterop.SetupModule(LyraModules.Chart);
        _script.Mode = JSRuntimeMode.Loose;
    }

    [Theory]
    [InlineData(240)]
    [InlineData(296)]
    [InlineData(343)]
    [InlineData(736)]
    [InlineData(1216)]
    public async Task Measured_AxisTextShowsAtTwelvePixelsAtLeast_AndNoCategoryCoversAnother(double width)
    {
        var chart = RenderDaily(1);

        await MeasureAsync(chart, width);

        var (viewLeft, viewWidth) = ViewBox(chart);
        var size = TextSize(chart);
        Assert.True(size * width / viewWidth >= Minimum - 0.01, $"{size * width / viewWidth}px at {width}px");

        // The categories written stand apart and inside the drawing.
        var boxes = chart.FindAll(".lyra-chart__axis--category text").Select(text => Extent(text, size)).ToList();
        Assert.True(boxes.Count >= 2);
        Assert.All(boxes, box => Assert.True(box.Left >= viewLeft - 0.01 && box.Right <= viewLeft + viewWidth + 0.01, $"{box} leaves the drawing"));
        Assert.All(boxes.Zip(boxes.Skip(1)), pair => Assert.True(pair.First.Right <= pair.Second.Left, $"{pair.First} covers {pair.Second}"));
    }

    [Fact]
    public async Task Measured_ALongAmountKeepsItsPlaceLeftOfThePlot_BesideItsAxisTitle()
    {
        var chart = Render<LyraChart>(parameters => parameters
            .Add(component => component.Label, "Trend")
            .AddChildContent(builder =>
            {
                builder.OpenComponent<LyraValueAxis>(0);
                builder.AddAttribute(1, nameof(LyraValueAxis.Maximum), 100_000d);
                builder.AddAttribute(2, nameof(LyraValueAxis.FormatValue), (Func<double, string>)(value => value.ToString("#,##0 €", CultureInfo.GetCultureInfo("fr-FR"))));
                builder.CloseComponent();
                builder.OpenComponent<LyraAxisTitle>(3);
                builder.AddAttribute(4, nameof(LyraAxisTitle.Text), "Euros");
                builder.AddAttribute(5, nameof(LyraAxisTitle.Orientation), LyraOrientation.Vertical);
                builder.CloseComponent();
                builder.OpenComponent<LyraLineSeries>(6);
                builder.AddAttribute(7, nameof(LyraLineSeries.Data), (IReadOnlyList<LyraChartPoint>)[new(0, 50_000), new(1, 95_000)]);
                builder.CloseComponent();
            }));

        await MeasureAsync(chart, 280);

        var size = TextSize(chart);
        var amounts = chart.FindAll(".lyra-chart__axis--value text").Select(text => Extent(text, size)).ToList();
        var title = Number(chart.Find(".lyra-chart__axis-title"), "x") + (size / 2);
        Assert.All(amounts, amount => Assert.True(amount.Left >= title, $"{amount} starts under the title, which ends at {title}"));
        // Large enough text is also written less often: every graduation a line apart.
        var heights = chart.FindAll(".lyra-chart__axis--value text").Select(text => Number(text, "y")).ToList();
        Assert.All(heights.Zip(heights.Skip(1)), pair => Assert.True(pair.First - pair.Second >= size, $"{pair}"));
    }

    [Fact]
    public async Task Measured_TheNamesOfHorizontalBarsFitLeftOfThePlot_ALongOneCutWithItsWholeNameInItsTip()
    {
        const string Long = "A very long name of a team that no drawing could give its whole width to";
        var chart = Render<LyraChart>(parameters => parameters
            .Add(component => component.Label, "Teams")
            .AddChildContent(builder =>
            {
                builder.OpenComponent<LyraCategoryAxis>(0);
                builder.AddAttribute(1, nameof(LyraCategoryAxis.Labels), (IReadOnlyList<string>)["Luxembourg", Long]);
                builder.CloseComponent();
                builder.OpenComponent<LyraColumnSeries>(2);
                builder.AddAttribute(3, nameof(LyraColumnSeries.Horizontal), true);
                builder.AddAttribute(4, nameof(LyraColumnSeries.Data), (IReadOnlyList<LyraChartPoint>)[new(0, 3), new(1, 5)]);
                builder.CloseComponent();
            }));

        await MeasureAsync(chart, 296);

        var size = TextSize(chart);
        var names = chart.FindAll(".lyra-chart__axis--category text");
        Assert.Equal("Luxembourg", names[0].TextContent);
        Assert.EndsWith("…", names[1].TextContent, StringComparison.Ordinal);
        Assert.Equal(Long, names[1].GetAttribute("data-lyra-tip"));
        var (viewLeft, _) = ViewBox(chart);
        Assert.All(names, name => Assert.True(Extent(name, size).Left >= viewLeft - 0.01, name.TextContent));
    }

    [Fact]
    public async Task Measured_AutoMinimumWidthIsDropped_ByTheClassTheStylesheetReads()
    {
        var chart = Render<LyraChart>(parameters => parameters
            .Add(component => component.Label, "Trend")
            .Add(component => component.AspectRatio, 4)
            .Add(component => component.MinWidth, LyraChartMinWidth.Auto)
            .AddChildContent<LyraLineSeries>(series => series.Add(line => line.Data, [new LyraChartPoint(0, 1), new LyraChartPoint(1, 3)])));
        Assert.DoesNotContain("lyra-chart--live", chart.Find("figure").ClassList);

        await MeasureAsync(chart, 760);

        Assert.Contains("lyra-chart--live", chart.Find("figure").ClassList);
        var styles = File.ReadAllText(Path.Combine(ShippedLookTests.RepositoryRoot(), "src", "LyraEuropa.Blazor", "Styles", "09-charts-scheduling.css"));
        Assert.Contains(".lyra-chart--live[class*=\"lyra-chart--min-\"] { --lyra-chart-auto-min-width: 0px; }", styles, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Measured_AWideChartInANarrowCardIsDrawnAt176PixelsOfHeightAtLeast()
    {
        var chart = RenderDaily(4);

        await MeasureAsync(chart, 264);

        var (_, viewWidth) = ViewBox(chart);
        Assert.Equal(264d / 176 * 100, viewWidth, 2);
    }

    [Fact]
    public void NotMeasured_TheDrawingKeepsItsOwnSizes()
    {
        var chart = RenderDaily(1);

        Assert.False(chart.Find(".lyra-chart__parts").HasAttribute("font-size"));
        Assert.DoesNotContain("lyra-chart__svg--measured", chart.Find("svg.lyra-chart__svg").GetAttribute("class"), StringComparison.Ordinal);
    }

    [Fact]
    public void AChartThatWillBeMeasured_HasItsSmallestHeightAndNoAutoWidth_FromItsFirstRender()
    {
        var chart = Render<LyraChart>(parameters => parameters
            .Add(component => component.Label, "Trend")
            .Add(component => component.AspectRatio, 4)
            .Add(component => component.MinWidth, LyraChartMinWidth.Auto)
            .SetAssignedRenderMode(RenderMode.InteractiveServer));

        Assert.Contains("lyra-chart--live", chart.Find("figure").ClassList);
        Assert.False(chart.Find(".lyra-chart__parts").HasAttribute("font-size"));
        var styles = File.ReadAllText(Path.Combine(ShippedLookTests.RepositoryRoot(), "src", "LyraEuropa.Blazor", "Styles", "09-charts-scheduling.css"));
        Assert.Contains($".lyra-chart--live .lyra-chart__svg {{ min-height: min({LyraChartContext.MinimumDrawingPixels}px,", styles, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(350)]
    [InlineData(369)]
    [InlineData(560)]
    public async Task Measured_InADesktopCard_LongPieNamesStayJoinedToTheirSlices_InLines(double width)
    {
        // The width of a third of a 1280px page, where a label on one line leaves no room for the ring.
        var chart = RenderPie(LyraPieLabels.NameAndPercent, legend: false, aspectRatio: 1.6);

        await MeasureAsync(chart, width);

        Assert.Empty(chart.FindAll(".lyra-chart__slice-labels"));
        var labels = chart.FindAll(".lyra-chart__pie-labels text");
        Assert.Equal(3, labels.Count);
        Assert.Equal(3, chart.FindAll(".lyra-chart__pie-labels polyline").Count);
        var words = string.Join(' ', labels[0].QuerySelectorAll("tspan").Select(line => line.TextContent));
        Assert.StartsWith("Reception and visitor lobby", words, StringComparison.Ordinal);
        Assert.Null(labels[0].GetAttribute("data-lyra-tip"));
        var (viewLeft, viewWidth) = ViewBox(chart);
        var size = TextSize(chart);
        Assert.True(size * width / viewWidth >= Minimum - 0.01);
        foreach (var line in chart.FindAll(".lyra-chart__pie-labels tspan"))
        {
            var length = line.TextContent.Length * LyraChartContext.CharacterWidthAt(size);
            var x = Number(line, "x");
            var (left, right) = line.ParentElement!.GetAttribute("text-anchor") == "end" ? (x - length, x) : (x, x + length);
            Assert.True(left >= viewLeft && right <= viewLeft + viewWidth, $"« {line.TextContent} » leaves the drawing");
        }
    }

    [Fact]
    public void Stylesheet_BreaksAVeryLongWordOfALegend_AndShowsTheFocusOfThePlot()
    {
        var css = StylesheetSource.Read();

        Assert.Matches(@"\.lyra-chart__legend-item\s*\{[^}]*max-inline-size:\s*100%;[^}]*min-inline-size:\s*0;[^}]*overflow-wrap:\s*anywhere;", css);
        Assert.Matches(@"\.lyra-chart__legend-toggle\s*\{[^}]*min-inline-size:\s*0;", css);
        Assert.Matches(@"\.lyra-chart__svg:has\(\.lyra-chart__hover:focus-visible\)\s*\{[^}]*box-shadow:\s*var\(--lyra-focus-ring-inset\);", css);
    }

    // Advances in em of the letters used below, measured in a browser: the wider of Segoe UI and Arial.
    private static readonly Dictionary<char, double> Advances = new()
    {
        ['A'] = 0.67, ['B'] = 0.67, ['C'] = 0.72, ['D'] = 0.72, ['E'] = 0.67, ['F'] = 0.61, ['G'] = 0.78, ['H'] = 0.72, ['I'] = 0.28,
        ['K'] = 0.67, ['L'] = 0.56, ['M'] = 0.9, ['N'] = 0.75, ['O'] = 0.78, ['P'] = 0.67, ['Q'] = 0.78, ['R'] = 0.72, ['S'] = 0.67,
        ['T'] = 0.61, ['U'] = 0.72, ['V'] = 0.67, ['W'] = 0.94, ['X'] = 0.67, ['Y'] = 0.67, [' '] = 0.28, ['\u00A0'] = 0.28, ['%'] = 0.89, ['…'] = 1,
        ['0'] = 0.56, ['1'] = 0.56, ['2'] = 0.56, ['3'] = 0.56, ['4'] = 0.56, ['5'] = 0.56, ['6'] = 0.56, ['7'] = 0.56, ['8'] = 0.56, ['9'] = 0.56,
        ['東'] = 1, ['京'] = 1, ['中'] = 1, ['央'] = 1, ['倉'] = 1, ['庫'] = 1, ['第'] = 1, ['二'] = 1, ['工'] = 1, ['場'] = 1, ['本'] = 1, ['社'] = 1
    };

    private static double Shown(string text, double size) => text.Sum(letter => Advances[letter]) * size;

    public static TheoryData<string, string, string> WideNames => new()
    {
        { "NORTH WAREHOUSE", "MAINTENANCE WORKSHOP", "HEAD OFFICE" },
        { "LONG TERM EQUIPMENT RENTAL", "COMMON ROOM", "MAIN HOUSE COMMONS" },
        { "WWW MMM WWW", "MMMMM WWWWW MMMMM", "WM" },
        { "東京中央倉庫", "第二工場", "本社" }
    };

    [Theory]
    [MemberData(nameof(WideNames))]
    public async Task Measured_NamesInCapitalsOrIdeographs_StayInTheDrawing_FromAPhoneToADesktopCard(string first, string second, string third)
    {
        var chart = Render<LyraChart>(parameters => parameters
            .Add(component => component.Label, "Allocation")
            .Add(component => component.AspectRatio, 1.6)
            .AddChildContent(builder =>
            {
                builder.OpenComponent<LyraPieSeries>(0);
                builder.AddAttribute(1, nameof(LyraPieSeries.Data), (IReadOnlyList<LyraChartSlice>)[new(first, 41), new(second, 36), new(third, 23)]);
                builder.AddAttribute(2, nameof(LyraPieSeries.OutsideLabels), LyraPieLabels.NameAndPercent);
                builder.CloseComponent();
            }));
        var written = 0;

        for (var width = 300; width <= 600; width += 5)
        {
            await MeasureAsync(chart, width);

            var size = TextSize(chart);
            var (viewLeft, viewWidth) = ViewBox(chart);
            foreach (var label in chart.FindAll(".lyra-chart__pie-labels text"))
            {
                foreach (var line in label.QuerySelectorAll("tspan").DefaultIfEmpty(label))
                {
                    written++;
                    var x = Number(line, "x");
                    var length = Shown(line.TextContent, size);
                    var (left, right) = label.GetAttribute("text-anchor") == "end" ? (x - length, x) : (x, x + length);
                    Assert.True(left >= viewLeft && right <= viewLeft + viewWidth, $"{width}px: « {line.TextContent} » spans {left:0.0} to {right:0.0} in {viewLeft:0.0} to {viewLeft + viewWidth:0.0}");
                }
            }
        }

        Assert.True(written > 100, $"only {written} lines were written beside the disc");
    }

    [Theory]
    [InlineData("NORTH WAREHOUSE")]
    [InlineData("LONG TERM EQUIPMENT RENTAL")]
    [InlineData("東京中央倉庫")]
    public async Task Measured_ACutNameInCapitals_StaysInItsRoom(string name)
    {
        // Names of horizontal bars take 45 % of the drawing at most, past which they are cut.
        var chart = Render<LyraChart>(parameters => parameters
            .Add(component => component.Label, "Teams")
            .AddChildContent(builder =>
            {
                builder.OpenComponent<LyraCategoryAxis>(0);
                builder.AddAttribute(1, nameof(LyraCategoryAxis.Labels), (IReadOnlyList<string>)[$"{name} {name}", name]);
                builder.CloseComponent();
                builder.OpenComponent<LyraColumnSeries>(2);
                builder.AddAttribute(3, nameof(LyraColumnSeries.Horizontal), true);
                builder.AddAttribute(4, nameof(LyraColumnSeries.Data), (IReadOnlyList<LyraChartPoint>)[new(0, 3), new(1, 5)]);
                builder.CloseComponent();
            }));

        for (var width = 300; width <= 600; width += 20)
        {
            await MeasureAsync(chart, width);

            var (viewLeft, _) = ViewBox(chart);
            Assert.All(chart.FindAll(".lyra-chart__axis--category text"), text =>
                Assert.True(Number(text, "x") - Shown(text.TextContent, TextSize(chart)) >= viewLeft, $"{width}px: « {text.TextContent} » leaves the drawing"));
        }
    }

    [Fact]
    public async Task Measured_AFigureWrittenWithSpaces_IsNeverBroken()
    {
        var chart = Render<LyraChart>(parameters => parameters
            .Add(component => component.Label, "Allocation")
            .Add(component => component.AspectRatio, 1.6)
            .AddChildContent(builder =>
            {
                builder.OpenComponent<LyraPieSeries>(0);
                builder.AddAttribute(1, nameof(LyraPieSeries.Data), (IReadOnlyList<LyraChartSlice>)[new("Meeting rooms", 10), new("Archive storage", 90)]);
                builder.AddAttribute(2, nameof(LyraPieSeries.OutsideLabels), LyraPieLabels.NameAndValue);
                builder.AddAttribute(3, nameof(LyraPieSeries.FormatValue), (Func<double, string>)(value => $"{value:0} 000 €"));
                builder.CloseComponent();
            }));

        await MeasureAsync(chart, 264);

        var lines = chart.FindAll(".lyra-chart__pie-labels tspan").Select(line => line.TextContent).ToList();
        Assert.NotEmpty(lines);
        Assert.All(["10\u00A0000\u00A0€", "90\u00A0000\u00A0€"], figure => Assert.Contains(lines, line => line.EndsWith(figure, StringComparison.Ordinal)));
    }

    [Fact]
    public void PieLabels_NeverCoverEachOther_NorTheDisc_NorCrossTheirLeaderLines()
    {
        // Every shape a ring takes: few or many slices, tiny ones side by side, long names, narrow and wide cards.
        var random = new Random(25);
        string[] names = ["Yard", "Meeting room", "Reception and lobby", "Archive storage", "Open workshop, stores", "Attic"];
        var laidOut = 0;
        for (var round = 0; round < 3000; round++)
        {
            var values = Enumerable.Range(0, random.Next(1, 10)).Select(_ => Math.Pow(random.NextDouble(), 3) + 0.005).ToArray();
            var texts = values.Select(_ => $"{names[random.Next(names.Length)]} {random.Next(100)}%").ToArray();
            var start = 0d;
            var middles = values.Select(value =>
            {
                var sweep = value / values.Sum() * 359.999;
                start += sweep;
                return start - (sweep / 2);
            }).ToArray();
            var size = 3 + (random.NextDouble() * 4);
            var halfWidth = 50 + (random.NextDouble() * 60);
            if (PieLabelLayout.Fit(texts, middles, halfWidth, size) is not { } layout)
            {
                continue;
            }

            laidOut++;
            var boxes = layout.Labels.Select((label, index) => (Label: label, Name: $"round {round}, « {texts[index]} »", Box: Box(label, size))).ToList();
            var leaders = layout.Labels.Select(label => label.Points.Split(' ').Select(point => point.Split(',').Select(part => double.Parse(part, CultureInfo.InvariantCulture)).ToArray()).Select(point => (X: point[0], Y: point[1])).ToArray()).ToList();
            for (var index = 0; index < boxes.Count; index++)
            {
                var (label, name, box) = boxes[index];
                Assert.Equal(texts[index], string.Join(' ', label.Lines.Select(line => line.Text)));
                Assert.True(box.Left >= 50 - halfWidth && box.Right <= 50 + halfWidth && box.Top >= -0.01 && box.Bottom <= 100.01, $"{name} leaves the drawing: {box}");
                Assert.True(box.Left > 50 + layout.Radius || box.Right < 50 - layout.Radius, $"{name} covers the disc");
                Assert.All(leaders[index].Zip(leaders[index].Skip(1)), segment => Assert.True(Nearest(segment.First, segment.Second) >= layout.Radius - 0.05, $"the leader line of {name} crosses the disc"));
                for (var other = index + 1; other < boxes.Count; other++)
                {
                    var (_, otherName, second) = boxes[other];
                    Assert.False(box.Left < second.Right && second.Left < box.Right && box.Top < second.Bottom && second.Top < box.Bottom, $"{name} covers {otherName}");
                    Assert.False(Cross(leaders[index], leaders[other]), $"the leader lines of {name} and {otherName} cross");
                }
            }
        }

        Assert.True(laidOut > 1500, $"only {laidOut} rings had their labels beside them");
    }

    [Fact]
    public async Task Measured_PieLabelsThatCannotBeReadBesideTheDiscAreListedUnderTheDrawing()
    {
        var chart = RenderPie(LyraPieLabels.NameAndPercent, legend: false, aspectRatio: 2);
        await MeasureAsync(chart, 1000);
        Assert.NotEmpty(chart.FindAll(".lyra-chart__pie-labels text"));
        Assert.Empty(chart.FindAll(".lyra-chart__slice-labels"));

        await MeasureAsync(chart, 200);

        Assert.Empty(chart.FindAll(".lyra-chart__pie-labels"));
        var listed = chart.FindAll(".lyra-chart__slice-labels li").Select(item => item.TextContent.Trim()).ToList();
        Assert.Equal(3, listed.Count);
        Assert.StartsWith("Reception and visitor lobby", listed[0], StringComparison.Ordinal);
    }

    [Fact]
    public async Task Measured_PieNamesAloneAreLeftToTheLegend()
    {
        var chart = RenderPie(LyraPieLabels.Name, legend: true);

        await MeasureAsync(chart, 296);

        Assert.Empty(chart.FindAll(".lyra-chart__pie-labels"));
        Assert.Empty(chart.FindAll(".lyra-chart__slice-labels"));
    }

    [Fact]
    public async Task Measured_ALegendThatNoLongerFitsBesideThePlotGoesUnderTheDrawing()
    {
        var chart = Render<LyraChart>(parameters => parameters
            .Add(component => component.Label, "Trend")
            .AddChildContent(builder =>
            {
                builder.OpenComponent<LyraLineSeries>(0);
                builder.AddAttribute(1, nameof(LyraLineSeries.Title), "Decisions taken");
                builder.AddAttribute(2, nameof(LyraLineSeries.Data), (IReadOnlyList<LyraChartPoint>)[new(0, 1), new(1, 3)]);
                builder.CloseComponent();
                builder.OpenComponent<LyraLegend>(3);
                builder.AddAttribute(4, nameof(LyraLegend.Placement), LyraLegendPlacement.Right);
                builder.CloseComponent();
            }));
        await MeasureAsync(chart, 900);
        Assert.NotEmpty(chart.FindAll("g.lyra-chart__legend"));

        await MeasureAsync(chart, 240);

        Assert.Empty(chart.FindAll("g.lyra-chart__legend"));
        Assert.Contains("Decisions taken", chart.Find("ul.lyra-chart__legend--below").TextContent, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Measured_TheGraduationsOfTheRangeNavigatorFollowItsOwnWidth()
    {
        var chart = Render<LyraChart>(parameters => parameters
            .Add(component => component.Label, "Trend")
            .AddChildContent<LyraLineSeries>(series => series.Add(line => line.Data, [.. Enumerable.Range(0, 36).Select(month => new LyraChartPoint(month, month))]))
            .Add(component => component.FooterContent, (RenderFragment)(builder =>
            {
                builder.OpenComponent<LyraRangeNavigator>(0);
                builder.CloseComponent();
            })));

        await MeasureAsync(chart, 296);

        var ticks = chart.Find(".lyra-range-navigator__ticks");
        var view = ticks.GetAttribute("viewBox")!.Split(' ').Select(part => double.Parse(part, CultureInfo.InvariantCulture)).ToArray();
        var size = Number(ticks, "font-size");
        Assert.True(size * 296 / view[2] >= Minimum - 0.01);
        Assert.Equal(size + 2, view[3], 3);
        var boxes = chart.FindAll(".lyra-range-navigator__ticks text").Select(text => Extent(text, size)).ToList();
        Assert.All(boxes.Zip(boxes.Skip(1)), pair => Assert.True(pair.First.Right <= pair.Second.Left, $"{pair.First} covers {pair.Second}"));
    }

    [Fact]
    public async Task Measured_TheTextOfASmallGaugeShowsAtTwelvePixelsAtLeast()
    {
        var gauge = Render<LyraArcGauge>(parameters => parameters.AddChildContent<LyraArcGaugeScale>(scale => scale
            .AddChildContent<LyraArcGaugeScaleValue>(value => value.Add(item => item.Value, 62))));
        Assert.Equal("0 0 100 62", gauge.Find("svg").GetAttribute("viewBox"));

        await MeasureAsync(gauge, 120);

        Assert.All(gauge.FindAll("text"), text => Assert.True(Number(text, "font-size") * 1.2 >= Minimum - 0.01, text.OuterHtml));
        var baseline = Number(gauge.Find(".lyra-arc-gauge__limit"), "y");
        var height = double.Parse(gauge.Find("svg").GetAttribute("viewBox")!.Split(' ')[3], CultureInfo.InvariantCulture);
        Assert.True(baseline + 2 <= height + 0.001, $"the bounds at {baseline} leave the drawing of {height}");
    }

    private IRenderedComponent<LyraChart> RenderDaily(double aspectRatio) =>
        Render<LyraChart>(parameters => parameters
            .Add(component => component.Label, "Daily")
            .Add(component => component.AspectRatio, aspectRatio)
            .AddChildContent(builder =>
            {
                builder.OpenComponent<LyraCategoryAxis>(0);
                builder.AddAttribute(1, nameof(LyraCategoryAxis.Labels), (IReadOnlyList<string>)Days);
                builder.CloseComponent();
                builder.OpenComponent<LyraValueAxis>(2);
                builder.AddAttribute(3, nameof(LyraValueAxis.Automatic), true);
                builder.CloseComponent();
                builder.OpenComponent<LyraLineSeries>(4);
                builder.AddAttribute(5, nameof(LyraLineSeries.Data), (IReadOnlyList<LyraChartPoint>)[.. Days.Select((_, day) => new LyraChartPoint(day, day % 7))]);
                builder.CloseComponent();
            }));

    private IRenderedComponent<LyraChart> RenderPie(LyraPieLabels labels, bool legend, double aspectRatio = 1) =>
        Render<LyraChart>(parameters => parameters
            .Add(component => component.Label, "Allocation")
            .Add(component => component.AspectRatio, aspectRatio)
            .AddChildContent(builder =>
            {
                builder.OpenComponent<LyraPieSeries>(0);
                builder.AddAttribute(1, nameof(LyraPieSeries.Data), (IReadOnlyList<LyraChartSlice>)
                    [new("Reception and visitor lobby", 12), new("Archive storage", 51), new("Offices", 24)]);
                builder.AddAttribute(2, nameof(LyraPieSeries.OutsideLabels), labels);
                builder.CloseComponent();
                if (legend)
                {
                    builder.OpenComponent<LyraLegend>(3);
                    builder.CloseComponent();
                }
            }));

    // What the chart script does: it reports to each drawing it was attached to the width it is shown at. The
    // drawing of a chart and the graduations of its navigator are as wide as each other.
    private async Task MeasureAsync<TComponent>(IRenderedComponent<TComponent> component, double width)
        where TComponent : IComponent
    {
        var watchers = _script.Invocations["attach"].Select(invocation => (DotNetObjectReference<ChartSizeWatcher>)invocation.Arguments[1]!).ToList();
        Assert.NotEmpty(watchers);
        foreach (var watcher in watchers)
        {
            await component.InvokeAsync(() => watcher.Value.OnSizedAsync(width, 0));
        }
    }

    private static double TextSize(IRenderedComponent<LyraChart> chart) => Number(chart.Find(".lyra-chart__parts"), "font-size");

    private static (double Left, double Width) ViewBox(IRenderedComponent<LyraChart> chart)
    {
        var parts = chart.Find("svg.lyra-chart__svg").GetAttribute("viewBox")!.Split(' ').Select(part => double.Parse(part, CultureInfo.InvariantCulture)).ToArray();
        return (parts[0], parts[2]);
    }

    // The box of a label, its width estimated as the chart estimates it.
    private static (double Left, double Top, double Right, double Bottom) Box(PieLabelLayout.Label label, double size)
    {
        var width = label.Lines.Max(line => line.Text.Length) * LyraChartContext.CharacterWidthAt(size);
        var left = label.Anchor == "end" ? label.X - width : label.X;
        return (left, label.Lines[0].Y - (size / 2), left + width, label.Lines[^1].Y + (size / 2));
    }

    // How near a segment passes to the centre of the disc, sampled along it.
    private static double Nearest((double X, double Y) from, (double X, double Y) to) =>
        Enumerable.Range(0, 21).Min(step => Hypotenuse(from.X + ((to.X - from.X) * step / 20) - 50, from.Y + ((to.Y - from.Y) * step / 20) - 50));

    private static double Hypotenuse(double x, double y) => Math.Sqrt((x * x) + (y * y));

    // Whether two lines go through each other; lines that run along one another around the disc do not.
    private static bool Cross((double X, double Y)[] first, (double X, double Y)[] second)
    {
        const double Tolerance = 0.05;
        static double Side((double X, double Y) a, (double X, double Y) b, (double X, double Y) c) =>
            (((b.X - a.X) * (c.Y - a.Y)) - ((b.Y - a.Y) * (c.X - a.X))) / Math.Max(1e-9, Hypotenuse(b.X - a.X, b.Y - a.Y));
        return first.Zip(first.Skip(1)).Any(one => second.Zip(second.Skip(1)).Any(two =>
        {
            var (a, b) = (Side(one.First, one.Second, two.First), Side(one.First, one.Second, two.Second));
            var (c, d) = (Side(two.First, two.Second, one.First), Side(two.First, two.Second, one.Second));
            return Math.Min(Math.Abs(a), Math.Abs(b)) > Tolerance && Math.Min(Math.Abs(c), Math.Abs(d)) > Tolerance
                && a * b < 0 && c * d < 0;
        }));
    }

    private static double Number(AngleSharp.Dom.IElement element, string attribute) =>
        double.Parse(element.GetAttribute(attribute)!, CultureInfo.InvariantCulture);

    // The extent of a text along its line, estimated as the chart estimates it.
    private static (double Left, double Right) Extent(AngleSharp.Dom.IElement text, double size)
    {
        var x = Number(text, "x");
        var width = text.TextContent.Length * LyraChartContext.CharacterWidthAt(size);
        return text.GetAttribute("text-anchor") switch
        {
            "middle" => (x - (width / 2), x + (width / 2)),
            "end" => (x - width, x),
            _ => (x, x + width)
        };
    }

    [Fact]
    public async Task Measured_TheValuesUnderHorizontalBars_StandApartInsideTheDrawing()
    {
        var chart = Render<LyraChart>(parameters => parameters
            .Add(component => component.Label, "Teams")
            .AddChildContent(builder =>
            {
                builder.OpenComponent<LyraValueAxis>(0);
                builder.AddAttribute(1, nameof(LyraValueAxis.Maximum), 1_000_000d);
                builder.AddAttribute(2, nameof(LyraValueAxis.FormatValue), (Func<double, string>)(value => value.ToString("#,##0 units", CultureInfo.InvariantCulture)));
                builder.CloseComponent();
                builder.OpenComponent<LyraColumnSeries>(3);
                builder.AddAttribute(4, nameof(LyraColumnSeries.Horizontal), true);
                builder.AddAttribute(5, nameof(LyraColumnSeries.Data), (IReadOnlyList<LyraChartPoint>)[new(0, 300_000), new(1, 900_000)]);
                builder.CloseComponent();
            }));
        var written = chart.FindAll(".lyra-chart__axis--value text").Count;

        await MeasureAsync(chart, 280);

        var size = TextSize(chart);
        var (viewLeft, viewWidth) = ViewBox(chart);
        var boxes = chart.FindAll(".lyra-chart__axis--value text").Select(text => Extent(text, size)).ToList();
        Assert.InRange(boxes.Count, 2, written - 1);
        Assert.All(boxes, box => Assert.True(box.Left >= viewLeft - 0.01 && box.Right <= viewLeft + viewWidth + 0.01, $"{box} leaves the drawing"));
        Assert.All(boxes.Zip(boxes.Skip(1)), pair => Assert.True(pair.First.Right <= pair.Second.Left, $"{pair.First} covers {pair.Second}"));
    }

    [Fact]
    public void LongBoundsOfAGaugeScale_AreAnchoredToTheEdgesOfTheDrawing()
    {
        var gauge = Render<LyraArcGauge>(parameters => parameters
            .Add(component => component.Label, "Balance")
            .AddChildContent<LyraArcGaugeScale>(scale => scale
                .Add(component => component.Minimum, -1_000_000_000)
                .Add(component => component.Maximum, 1_000_000_000)));

        var limits = gauge.FindAll(".lyra-arc-gauge__limit");
        Assert.Equal(["start", "end"], limits.Select(limit => limit.GetAttribute("text-anchor")));
        Assert.Equal(["0", "100"], limits.Select(limit => limit.GetAttribute("x")));
    }

    [Fact]
    public void APieDrawnOutsideAChart_WritesItsInsideLabelsAtTheDrawnSize()
    {
        var pie = Render<LyraPieSeries>(parameters => parameters
            .Add(component => component.Data, [new LyraChartSlice("A", 60), new LyraChartSlice("B", 40)])
            .Add(component => component.InsideLabels, LyraPieLabels.NameAndPercent));

        // 0.34 of the thickness of a ring of radius 42.
        var labels = pie.FindAll(".lyra-chart__pie-inside text");
        Assert.Equal(2, labels.Count);
        Assert.All(labels, label => Assert.Equal(42 * (1 - LyraChartGeometry.DonutHole) * 0.34, Number(label, "font-size"), 3));

        // Long labels around it shrink the disc, and that share with it: the text stops at the size of an unmeasured drawing.
        pie.Render(parameters => parameters
            .Add(component => component.InsideLabels, LyraPieLabels.Name)
            .Add(component => component.OutsideLabels, LyraPieLabels.NameAndValue)
            .Add(component => component.FormatValue, _ => new string('W', 40)));

        labels = pie.FindAll(".lyra-chart__pie-inside text");
        Assert.Equal(["A", "B"], labels.Select(label => label.TextContent));
        Assert.All(labels, label => Assert.Equal(LyraChartContext.FontSize, Number(label, "font-size")));
    }

    [Fact]
    public async Task ASizeWatcher_AttachesEachDrawingOnce_AndDoesNothingOnceDisposed()
    {
        var sizes = new List<double>();
        var watcher = new ChartSizeWatcher(JSInterop.JSRuntime, (width, _) =>
        {
            sizes.Add(width);
            return Task.CompletedTask;
        });
        await watcher.WatchAsync(new ElementReference("first"));
        await watcher.WatchAsync(new ElementReference("first"));
        await watcher.WatchAsync(new ElementReference("second"));
        await watcher.OnSizedAsync(300, 0);

        await watcher.DisposeAsync();
        await watcher.OnSizedAsync(400, 0);
        await watcher.WatchAsync(new ElementReference("third"));

        Assert.Equal([300], sizes);
        Assert.Equal(["first", "second"], _script.Invocations["attach"].Select(invocation => ((ElementReference)invocation.Arguments[0]!).Id));
        Assert.Equal("second", ((ElementReference)Assert.Single(_script.Invocations["detach"]).Arguments[0]!).Id);
    }

    [Fact]
    public async Task ASizeWatcherThatNeverWatched_ImportsNothing()
    {
        await new ChartSizeWatcher(JSInterop.JSRuntime, (_, _) => Task.CompletedTask).DisposeAsync();

        Assert.Empty(JSInterop.Invocations["import"]);
    }
}

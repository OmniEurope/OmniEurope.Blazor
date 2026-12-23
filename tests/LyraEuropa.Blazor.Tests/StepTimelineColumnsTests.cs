using Bunit;
using LyraEuropa.Blazor.Components;
using Microsoft.Extensions.DependencyInjection;

namespace LyraEuropa.Blazor.Tests;

/// <summary>
/// What the lot 9 added to <see cref="LyraStepTimeline"/>: the columns of values beside the durations
/// (<see cref="LyraStepTimelineColumn"/>) and the fill of a running step against its usual duration
/// (<see cref="LyraStepTimelineStep.ExpectedDuration"/>).
/// </summary>
public sealed class StepTimelineColumnsTests : LyraBunitContext
{
    private static readonly DateTimeOffset Run = new(2026, 3, 2, 9, 0, 0, TimeSpan.Zero);

    private static readonly IReadOnlyList<LyraStepTimelineStep> Steps =
    [
        new("Build", Run, Run.AddSeconds(120), LyraStepTimelineStatus.Success) { ExpectedDuration = TimeSpan.FromSeconds(100) },
        new("Test", Run.AddSeconds(120), null, LyraStepTimelineStatus.Running) { ExpectedDuration = TimeSpan.FromSeconds(120) }
    ];

    [Fact]
    public void Progress_OnlyForARunningStepWithAPositiveUsualDuration()
    {
        StepTimelineBar Bar(LyraStepTimelineStatus status, TimeSpan? expected, double seconds) =>
            new(new LyraStepTimelineStep("S", Run, null, status) { ExpectedDuration = expected }, 0, 100, TimeSpan.Zero, TimeSpan.FromSeconds(seconds));

        Assert.Null(StepTimelineLayout.ProgressOf(Bar(LyraStepTimelineStatus.Success, TimeSpan.FromSeconds(10), 5)));
        Assert.Null(StepTimelineLayout.ProgressOf(Bar(LyraStepTimelineStatus.Running, null, 5)));
        Assert.Null(StepTimelineLayout.ProgressOf(Bar(LyraStepTimelineStatus.Running, TimeSpan.Zero, 5)));
        Assert.Equal(new StepTimelineProgress(0.5, 0), StepTimelineLayout.ProgressOf(Bar(LyraStepTimelineStatus.Running, TimeSpan.FromSeconds(10), 5)));
        Assert.Equal(new StepTimelineProgress(1, 0.5), StepTimelineLayout.ProgressOf(Bar(LyraStepTimelineStatus.Running, TimeSpan.FromSeconds(10), 15)));
        Assert.Equal(new StepTimelineProgress(1, 1), StepTimelineLayout.ProgressOf(Bar(LyraStepTimelineStatus.Running, TimeSpan.FromSeconds(10), 45)));
    }

    [Fact]
    public void RunningStep_FillsItsBarUpToItsUsualDuration_AndSaysHowFar()
    {
        var timeline = RenderAfter(180, Steps);

        var rows = timeline.FindAll(".lyra-step-timeline__step");
        Assert.Empty(rows[0].QuerySelectorAll(".lyra-step-timeline__progress"));

        // Test ran 60 s of its usual 120 s: half of its bar, which spans 180-120 = 60 s of 180 s.
        var progress = rows[1].QuerySelector(".lyra-step-timeline__progress")!;
        Assert.Equal("66.667%", progress.GetAttribute("x"));
        Assert.Equal("16.667%", progress.GetAttribute("width"));
        Assert.Null(rows[1].QuerySelector(".lyra-step-timeline__overrun"));
        Assert.Contains("50 % de la durée habituelle écoulés", rows[1].TextContent, StringComparison.Ordinal);
    }

    [Fact]
    public void RunningStep_PastItsUsualDuration_DrawsTheOverrunAndSaysSo()
    {
        var timeline = RenderAfter(60, [new LyraStepTimelineStep("Deploy", Run, null, LyraStepTimelineStatus.Running) { ExpectedDuration = TimeSpan.FromSeconds(40) }]);

        var row = timeline.Find(".lyra-step-timeline__step");
        Assert.Equal("100%", row.QuerySelector(".lyra-step-timeline__progress")!.GetAttribute("width"));
        Assert.Equal("50%", row.QuerySelector(".lyra-step-timeline__overrun")!.GetAttribute("width"));
        Assert.Contains("au-delà de la durée habituelle", row.TextContent, StringComparison.Ordinal);
        Assert.DoesNotContain("style=", timeline.Markup, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Columns_AreHeadedOnce_AndEachValueIsHeardWithItsTitle()
    {
        var timeline = RenderAfter(180, Steps,
            [
                new LyraStepTimelineColumn("Habituelle", step => step.ExpectedDuration is { } expected ? StepTimelineLayout.Format(expected) : null) { Description = "Durée médiane des dernières exécutions" },
                new LyraStepTimelineColumn("Agent", step => step.Name == "Build" ? "agent-1" : null),
                new LyraStepTimelineColumn("Vide", _ => null)
            ]);

        Assert.Contains("lyra-step-timeline--columns", timeline.Find("section").ClassList);
        var head = timeline.Find(".lyra-step-timeline__head");
        Assert.Equal("true", head.GetAttribute("aria-hidden"));
        var titles = head.QuerySelectorAll(".lyra-step-timeline__column");
        Assert.Equal(["Habituelle", "Agent"], titles.Select(title => title.TextContent));
        Assert.Equal("Durée médiane des dernières exécutions", titles[0].GetAttribute("title"));
        Assert.Null(titles[1].GetAttribute("title"));

        var rows = timeline.FindAll(".lyra-step-timeline__step");
        var build = rows[0].QuerySelectorAll(".lyra-step-timeline__column");
        Assert.Equal(2, build.Length);
        Assert.Equal("1m40", build[0].QuerySelector("[aria-hidden=true]")!.TextContent);
        Assert.Equal("Habituelle : 1m40", build[0].QuerySelector(".lyra-visually-hidden")!.TextContent);
        Assert.Equal("Agent : agent-1", build[1].QuerySelector(".lyra-visually-hidden")!.TextContent);

        // A blank cell keeps its place in the row, so the next column stays aligned, and says nothing.
        var test = rows[1].QuerySelectorAll(".lyra-step-timeline__column");
        Assert.Equal(2, test.Length);
        Assert.Empty(test[1].TextContent.Trim());
        Assert.Null(test[1].QuerySelector(".lyra-visually-hidden"));
    }

    [Fact]
    public void WithoutColumns_TheRowsAreDrawnAsBefore()
    {
        var timeline = RenderAfter(180, Steps, [new LyraStepTimelineColumn("Vide", _ => string.Empty)]);

        Assert.DoesNotContain("lyra-step-timeline--columns", timeline.Find("section").ClassList);
        Assert.Empty(timeline.FindAll(".lyra-step-timeline__columns"));
    }

    [Theory]
    [InlineData(LyraStepTimelineStatus.Success)]
    [InlineData(LyraStepTimelineStatus.Running)]
    [InlineData(LyraStepTimelineStatus.Failed)]
    [InlineData(LyraStepTimelineStatus.Skipped)]
    [InlineData(LyraStepTimelineStatus.Cancelled)]
    public void EveryStatus_HasItsClass(LyraStepTimelineStatus status)
    {
        var timeline = RenderAfter(10, [new LyraStepTimelineStep("S", Run, Run.AddSeconds(10), status)]);

        Assert.Contains($"lyra-step-timeline__step--{status.ToString().ToLowerInvariant()}", timeline.Find(".lyra-step-timeline__step").ClassList);
        Assert.Equal(5, Enum.GetValues<LyraStepTimelineStatus>().Length);
    }

    /// <summary>The timeline of <paramref name="steps"/> read <paramref name="seconds"/> after the run started, with <paramref name="columns"/> when given.</summary>
    private IRenderedComponent<LyraStepTimeline> RenderAfter(int seconds, IReadOnlyList<LyraStepTimelineStep> steps, IReadOnlyList<LyraStepTimelineColumn>? columns = null)
    {
        UseNow(Run.AddSeconds(seconds));
        return Render<LyraStepTimeline>(parameters =>
        {
            parameters.Add(component => component.Steps, steps);
            if (columns is not null)
            {
                parameters.Add(component => component.Columns, columns);
            }
        });
    }

    /// <summary>Registers a component clock reading <paramref name="now"/>, where a running step ends.</summary>
    private void UseNow(DateTimeOffset now) => Services.AddSingleton<TimeProvider>(new FixedTimeProvider(now));
}

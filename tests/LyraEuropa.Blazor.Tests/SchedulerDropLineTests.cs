using System.Globalization;
using AngleSharp.Dom;
using Bunit;
using LyraEuropa.Blazor.Components;

namespace LyraEuropa.Blazor.Tests;

/// <summary>
/// LyraScheduler, the drop line of a drag in the time grid: a line at the start of the slot under the pointer, with its time,
/// following the pointer slot by slot, gone on the drop and on a cancelled drag, and absent where a drop would change nothing.
/// The tests drive the drag handlers of the cells; the real pointer, the layout and the hiding on leaving the grid
/// (lyra-scheduler.js, tests/js/scheduler-drag.test.mjs) stay the business of the browser.
/// </summary>
public sealed class SchedulerDropLineTests : LyraBunitContext
{
    private const string Line = ".lyra-scheduler__drop-line";
    private static readonly DateTimeOffset Monday = new(2026, 6, 8, 0, 0, 0, TimeSpan.Zero);

    private IRenderedComponent<LyraScheduler> Render(LyraOrientation orientation, LyraCalendarView view = LyraCalendarView.Week, string culture = "fr-FR") =>
        Render<LyraScheduler>(parameters => parameters
            .Add(component => component.Date, Monday)
            .Add(component => component.View, view)
            .Add(component => component.Orientation, orientation)
            .Add(component => component.TimeZone, TimeZoneInfo.Utc)
            .Add(component => component.Culture, CultureInfo.GetCultureInfo(culture))
            .Add(component => component.DayStart, new TimeOnly(8, 0))
            .Add(component => component.DayEnd, new TimeOnly(12, 0))
            .Add(component => component.SlotDuration, TimeSpan.FromMinutes(30))
            .Add(component => component.Items, [new LyraSchedulerAppointment("a", "Revue", Monday.AddHours(9), Monday.AddHours(10))])
            .Add(component => component.OnAppointmentMove, (LyraSchedulerAppointmentMove _) => { }));

    private static IElement Block(IRenderedComponent<LyraScheduler> scheduler) => scheduler.Find("[data-lyra-scheduler-appointment='a']");

    [Theory]
    [InlineData(LyraOrientation.Vertical)]
    [InlineData(LyraOrientation.Horizontal)]
    public void Dragging_DrawsOneLineAtTheTargetedSlot_WithItsTime_AndNoneAfterTheDrop(LyraOrientation orientation)
    {
        var scheduler = Render(orientation);

        Assert.Empty(scheduler.FindAll(Line));
        Block(scheduler).DragStart();
        Assert.Empty(scheduler.FindAll(Line));

        // Tuesday, the fifth slot of the grid: 10:00 at half an hour a slot.
        scheduler.GridCell(orientation, 1, 4).DragEnter();
        var line = Assert.Single(scheduler.FindAll(Line));
        Assert.Same(scheduler.GridCell(orientation, 1, 4), line.ParentElement);
        Assert.Equal("10:00", line.TextContent);
        Assert.Equal("true", line.GetAttribute("aria-hidden"));
        Assert.Null(line.GetAttribute("style"));

        scheduler.GridCell(orientation, 1, 4).Drop();
        Assert.Empty(scheduler.FindAll(Line));
    }

    [Fact]
    public void TheLineFollowsThePointer_SlotBySlot_AcrossDays()
    {
        var scheduler = Render(LyraOrientation.Vertical);
        Block(scheduler).DragStart();

        scheduler.GridCell(LyraOrientation.Vertical, 0, 5).DragEnter();
        Assert.Equal("10:30", Assert.Single(scheduler.FindAll(Line)).TextContent);

        scheduler.GridCell(LyraOrientation.Vertical, 0, 6).DragEnter();
        var line = Assert.Single(scheduler.FindAll(Line));
        Assert.Equal("11:00", line.TextContent);
        Assert.Same(scheduler.GridCell(LyraOrientation.Vertical, 0, 6), line.ParentElement);

        scheduler.GridCell(LyraOrientation.Vertical, 3, 0).DragEnter();
        line = Assert.Single(scheduler.FindAll(Line));
        Assert.Equal("08:00", line.TextContent);
        Assert.Same(scheduler.GridCell(LyraOrientation.Vertical, 3, 0), line.ParentElement);
    }

    [Fact]
    public void TheTimeIsFormattedWithTheCultureOfTheScheduler_LikeItsOwnTimeLabels()
    {
        var scheduler = Render(LyraOrientation.Vertical, culture: "en-US");
        Block(scheduler).DragStart();

        scheduler.GridCell(LyraOrientation.Vertical, 1, 4).DragEnter();

        // The space before AM depends on the globalization data: a plain space under NLS (Windows), a narrow no-break
        // space (U+202F) under ICU (Linux). The expected text comes from the same culture rather than a literal.
        var line = Assert.Single(scheduler.FindAll(Line));
        Assert.Equal(new DateTime(2026, 6, 9, 10, 0, 0).ToString("t", CultureInfo.GetCultureInfo("en-US")), line.TextContent);
        Assert.StartsWith("10:00", line.TextContent, StringComparison.Ordinal);
        Assert.EndsWith("AM", line.TextContent, StringComparison.Ordinal);
        Assert.Equal(scheduler.FindAll(".lyra-scheduler-grid__table tbody tr")[4].QuerySelector("th time")!.TextContent, line.TextContent);
    }

    [Fact]
    public void ADayViewDrawsTheLineToo()
    {
        var scheduler = Render(LyraOrientation.Vertical, LyraCalendarView.Day);
        Block(scheduler).DragStart();

        scheduler.FindAll(".lyra-scheduler-grid__table tbody tr")[6].QuerySelector("td")!.DragEnter();

        Assert.Equal("11:00", Assert.Single(scheduler.FindAll(Line)).TextContent);
    }

    [Theory]
    [InlineData(LyraOrientation.Vertical)]
    [InlineData(LyraOrientation.Horizontal)]
    public void TheSlotWhereTheDropWouldChangeNothing_ShowsNoLine_AndSaysTheAppointmentStays(LyraOrientation orientation)
    {
        var scheduler = Render(orientation);
        Block(scheduler).DragStart();

        // The appointment starts on Monday 09:00, the third slot.
        scheduler.GridCell(orientation, 0, 2).DragEnter();

        Assert.Empty(scheduler.FindAll(Line));
        Assert.Equal("Revue reste à sa place.", scheduler.Instance.Announcement);

        // A slot where it can land draws the line again.
        scheduler.GridCell(orientation, 0, 3).DragEnter();
        Assert.Equal("09:30", Assert.Single(scheduler.FindAll(Line)).TextContent);
    }

    [Fact]
    public void TheLandingTimeIsAnnouncedInTheLiveRegion_OncePerSlot()
    {
        var scheduler = Render(LyraOrientation.Vertical);
        Block(scheduler).DragStart();

        scheduler.GridCell(LyraOrientation.Vertical, 1, 6).DragEnter();

        var announced = scheduler.Instance.Announcement;
        Assert.StartsWith("Relâchez pour déplacer Revue au ", announced, StringComparison.Ordinal);
        Assert.Contains("11:00", announced, StringComparison.Ordinal);
        Assert.Equal(announced, scheduler.Find("[role='status'][aria-live='polite'].lyra-visually-hidden").TextContent);

        // Entering the same slot again, from one of its children, says nothing new.
        scheduler.GridCell(LyraOrientation.Vertical, 1, 6).DragEnter();
        Assert.Equal(announced, scheduler.Instance.Announcement);
    }

    [Fact]
    public void ACancelledDrag_RemovesTheLine_AndAnnouncesThatTheAppointmentStays()
    {
        var scheduler = Render(LyraOrientation.Vertical);
        Block(scheduler).DragStart();
        scheduler.GridCell(LyraOrientation.Vertical, 1, 6).DragEnter();
        Assert.Single(scheduler.FindAll(Line));

        // Escape or a drop outside the grid: the browser ends the drag without a drop.
        Block(scheduler).DragEnd();

        Assert.Empty(scheduler.FindAll(Line));
        Assert.Empty(scheduler.FindAll(".lyra-scheduler__drop"));
        Assert.Equal("Revue reste à sa place.", scheduler.Instance.Announcement);
        Assert.DoesNotContain("lyra-scheduler--dragging", scheduler.Find(".lyra-scheduler").ClassList);
    }

    [Fact]
    public void ADragEndAfterTheDrop_AnnouncesNothingMore()
    {
        var scheduler = Render(LyraOrientation.Vertical);
        Block(scheduler).DragStart();
        scheduler.GridCell(LyraOrientation.Vertical, 1, 6).DragEnter();
        scheduler.GridCell(LyraOrientation.Vertical, 1, 6).Drop();
        var announced = scheduler.Instance.Announcement;

        Block(scheduler).DragEnd();

        Assert.Equal(announced, scheduler.Instance.Announcement);
        Assert.StartsWith("Revue déplacé", announced, StringComparison.Ordinal);
    }

    [Fact]
    public void WithoutAMoveHandler_NoDragStartsAndNoLineAppears()
    {
        var scheduler = Render<LyraScheduler>(parameters => parameters
            .MorningWeekInTheHostCulture([new LyraSchedulerAppointment("a", "Revue", Monday.AddHours(9), Monday.AddHours(10))]));

        Assert.Null(Block(scheduler).GetAttribute("draggable"));
        Block(scheduler).DragStart();
        scheduler.GridCell(LyraOrientation.Vertical, 1, 2).DragEnter();

        Assert.Empty(scheduler.FindAll(Line));
        Assert.DoesNotContain("lyra-scheduler--dragging", scheduler.Find(".lyra-scheduler").ClassList);
    }
}

using AngleSharp.Dom;
using Bunit;
using LyraEuropa.Blazor.Components;
using Microsoft.Extensions.DependencyInjection;

namespace LyraEuropa.Blazor.Tests;

/// <summary>
/// LyraScheduler.Orientation: Vertical keeps the time grid as it was, Horizontal runs the time along the row,
/// and a move reaches OnAppointmentMove with the same start through the drag path and the button path in both.
/// </summary>
public sealed class SchedulerOrientationTests : LyraBunitContext
{
    private static readonly DateTimeOffset Monday = new(2026, 6, 8, 0, 0, 0, TimeSpan.Zero);

    private IRenderedComponent<LyraScheduler> RenderWeek(
        LyraOrientation? orientation,
        IReadOnlyList<LyraSchedulerAppointment> items,
        Action<LyraSchedulerAppointmentMove>? onMove = null) =>
        Render<LyraScheduler>(parameters =>
        {
            parameters.MorningWeek(items);
            if (orientation is { } value)
            {
                parameters.Add(component => component.Orientation, value);
            }

            if (onMove is not null)
            {
                parameters.Add(component => component.OnAppointmentMove, onMove);
            }
        });

    [Fact]
    public void Vertical_IsTheDefault_AndKeepsTheTimeDownTheGrid()
    {
        var scheduler = RenderWeek(null, [new("a", "Revue", Monday.AddHours(9), Monday.AddHours(10))]);

        Assert.Equal(LyraOrientation.Vertical, scheduler.Instance.Orientation);
        Assert.DoesNotContain("lyra-scheduler--horizontal", scheduler.Find(".lyra-scheduler").ClassList);
        Assert.Empty(scheduler.FindAll(".lyra-scheduler-grid__corner"));

        // One header per day across the top, one row per slot, the time as the header of each row.
        var headers = scheduler.FindAll(".lyra-scheduler-grid__table thead th");
        Assert.Equal(8, headers.Count);
        Assert.Contains("lun.", headers[1].TextContent);
        var rows = scheduler.FindAll(".lyra-scheduler-grid__table tbody tr");
        Assert.Equal(4, rows.Count);
        Assert.Equal("08:00", rows[0].QuerySelector("th time")!.GetAttribute("datetime"));
        Assert.Equal("11:00", rows[3].QuerySelector("th time")!.GetAttribute("datetime"));

        // The appointment of Monday 09:00 starts in the second row, in the first day column.
        var block = scheduler.Find("[data-lyra-scheduler-appointment='a']");
        Assert.Same(scheduler.GridCell(LyraOrientation.Vertical, 0, 1), block.ParentElement);
    }

    [Fact]
    public void Horizontal_RunsTheTimeAlongTheRow_AndDrawsEachAppointmentOnItsDayRow()
    {
        var scheduler = RenderWeek(LyraOrientation.Horizontal,
        [
            new("a", "Revue", Monday.AddHours(9), Monday.AddHours(11)),
            new("b", "Comité", Monday.AddDays(2).AddHours(8), Monday.AddDays(2).AddHours(9)),
            new("c", "Appel", Monday.AddDays(2).AddHours(8), Monday.AddDays(2).AddHours(9))
        ]);

        Assert.Contains("lyra-scheduler--horizontal", scheduler.Find(".lyra-scheduler").ClassList);

        // The slot times head the columns after the corner; one row per day, the day as the header of its row.
        var headers = scheduler.FindAll(".lyra-scheduler-grid__table thead th");
        Assert.Equal(5, headers.Count);
        Assert.Single(scheduler.FindAll("thead th.lyra-scheduler-grid__corner"));
        Assert.Equal(["08:00", "09:00", "10:00", "11:00"], headers.Skip(1).Select(header => header.QuerySelector("time")!.GetAttribute("datetime")));
        Assert.All(headers, header => Assert.Equal("col", header.GetAttribute("scope")));
        var rows = scheduler.FindAll(".lyra-scheduler-grid__table tbody tr");
        Assert.Equal(7, rows.Count);
        Assert.All(rows, row => Assert.Equal("row", row.QuerySelector("th")!.GetAttribute("scope")));
        Assert.Contains("lun.", rows[0].QuerySelector("th")!.TextContent);
        Assert.All(rows, row => Assert.Equal(4, row.QuerySelectorAll("td").Length));

        // Monday 09:00 to 11:00 starts in the Monday row, in the 09:00 cell, and is two slots long.
        var block = scheduler.Find("[data-lyra-scheduler-appointment='a']");
        Assert.Same(scheduler.GridCell(LyraOrientation.Horizontal, 0, 1), block.ParentElement);
        Assert.Contains("lyra-scheduler__len-2-2", block.ClassList);

        // Two appointments that share their time stand in two lanes, and their row is two lanes high.
        Assert.Contains("lyra-scheduler-grid__row--lanes-2", rows[2].ClassList);
        Assert.DoesNotContain(rows[0].ClassList, name => name.StartsWith("lyra-scheduler-grid__row--lanes", StringComparison.Ordinal));
        Assert.Same(scheduler.GridCell(LyraOrientation.Horizontal, 2, 0), scheduler.Find("[data-lyra-scheduler-appointment='b']").ParentElement);
        Assert.Same(scheduler.GridCell(LyraOrientation.Horizontal, 2, 0), scheduler.Find("[data-lyra-scheduler-appointment='c']").ParentElement);
        Assert.Contains("lyra-scheduler__lanes-2", scheduler.Find("[data-lyra-scheduler-appointment='b']").ClassList);
    }

    [Theory]
    [InlineData(LyraOrientation.Vertical)]
    [InlineData(LyraOrientation.Horizontal)]
    public void DraggingOntoACell_ReportsTheStartOfThatDayAndSlot(LyraOrientation orientation)
    {
        LyraSchedulerAppointmentMove? moved = null;
        var scheduler = RenderWeek(orientation, [new("a", "Revue", Monday.AddHours(9), Monday.AddHours(10).AddMinutes(30))], move => moved = move);

        scheduler.Find("[data-lyra-scheduler-appointment='a']").DragStart();
        scheduler.GridCell(orientation, 1, 3).DragEnter();
        Assert.Contains("lyra-scheduler__drop", scheduler.GridCell(orientation, 1, 3).ClassList);
        scheduler.GridCell(orientation, 1, 3).Drop();

        // Tuesday 11:00, the duration kept.
        Assert.Equal(Monday.AddDays(1).AddHours(11), moved!.Start);
        Assert.Equal(Monday.AddDays(1).AddHours(12).AddMinutes(30), moved.End);
        Assert.Equal("a", moved.Appointment.Id);
    }

    [Theory]
    [InlineData(LyraOrientation.Vertical)]
    [InlineData(LyraOrientation.Horizontal)]
    public void MovingWithTheButtons_ReportsTheStartOfThatDayAndSlot(LyraOrientation orientation)
    {
        LyraSchedulerAppointmentMove? moved = null;
        var scheduler = RenderWeek(orientation, [new("a", "Revue", Monday.AddHours(9), Monday.AddHours(10))], move => moved = move);

        scheduler.Find("[data-lyra-scheduler-appointment='a'] .lyra-scheduler__move").Click();
        scheduler.GridCell(orientation, 4, 0).QuerySelector(".lyra-scheduler__place")!.Click();

        // Friday 08:00.
        Assert.Equal(Monday.AddDays(4).AddHours(8), moved!.Start);
        Assert.Equal(Monday.AddDays(4).AddHours(9), moved.End);
    }

    [Theory]
    [InlineData(LyraOrientation.Vertical)]
    [InlineData(LyraOrientation.Horizontal)]
    public void MonthView_IsTheSameInBothOrientations(LyraOrientation orientation)
    {
        var scheduler = Render<LyraScheduler>(parameters => parameters
            .Add(component => component.Date, Monday)
            .Add(component => component.View, LyraCalendarView.Month)
            .Add(component => component.TimeZone, TimeZoneInfo.Utc)
            .Add(component => component.Orientation, orientation));

        Assert.Empty(scheduler.FindAll(".lyra-scheduler-grid"));
        Assert.Single(scheduler.FindAll(".lyra-month-view"));
        Assert.Equal(7, scheduler.FindAll(".lyra-month-view__weekday").Count);
    }

    [Fact]
    public void Horizontal_NightGridCrossingMidnight_MarksTheColumnOfTheNextDay()
    {
        // 22:00 to 02:00 in one-hour slots: slots 0 and 1 are the evening, slots 2 and 3 the next morning.
        var scheduler = Render<LyraScheduler>(parameters => parameters
            .Add(component => component.Date, Monday)
            .Add(component => component.View, LyraCalendarView.Week)
            .Add(component => component.TimeZone, TimeZoneInfo.Utc)
            .Add(component => component.Orientation, LyraOrientation.Horizontal)
            .Add(component => component.DayStart, new TimeOnly(22, 0))
            .Add(component => component.DayEnd, new TimeOnly(2, 0)));

        const string Marker = "lyra-scheduler-grid__col--next-day";
        var headers = scheduler.FindAll(".lyra-scheduler-grid__table thead th.lyra-scheduler-grid__time");
        Assert.Equal(4, headers.Count);
        Assert.Equal("00:00", headers[2].QuerySelector("time")!.GetAttribute("datetime"));
        Assert.Equal([2], headers.Select((header, index) => (header, index)).Where(item => item.header.ClassList.Contains(Marker)).Select(item => item.index));

        var rows = scheduler.FindAll(".lyra-scheduler-grid__table tbody tr");
        Assert.Equal(7, rows.Count);
        Assert.All(rows, row =>
        {
            var cells = row.QuerySelectorAll("td");
            Assert.Equal(4, cells.Length);
            Assert.Equal([2], cells.Select((cell, index) => (cell, index)).Where(item => item.cell.ClassList.Contains(Marker)).Select(item => item.index));
        });
    }

    [Fact]
    public void TheNextDayMarker_IsALineNotATint_SoAPastSlotKeepsItsHatchingAlone()
    {
        // 1.14.3 marked the first slot of the next date by a line (colour of its top edge, or of the end edge of the slot
        // before it in the horizontal orientation). The tint that replaced it in 1.15.0 is gone: no rule of the marker
        // paints a background image, so the hatching of a past slot is the one rule that does.
        var rules = ShippedLookTests.Rules().Where(rule => rule.Selector.Contains("--next-day", StringComparison.Ordinal)).ToList();
        Assert.Equal(
            [".lyra-scheduler-grid__row--next-day > *", ".lyra-scheduler-grid__table :is(td, th):has(+ .lyra-scheduler-grid__col--next-day)"],
            rules.Select(rule => rule.Selector));
        Assert.All(rules, rule => Assert.DoesNotContain("background", rule.Body, StringComparison.Ordinal));
        Assert.Equal("var(--lyra-color-text-muted)", ShippedLookTests.Value(rules[0].Body, "border-block-start-color"));
        Assert.Equal("var(--lyra-color-text-muted)", ShippedLookTests.Value(rules[1].Body, "border-inline-end-color"));
        Assert.Contains(".lyra-scheduler__past { background-image:", StylesheetSource.Read(), StringComparison.Ordinal);
    }

    [Fact]
    public void Horizontal_DayStartingAtMidnightOrSameDayGrid_HasNoNextDayMarker()
    {
        var scheduler = RenderWeek(LyraOrientation.Horizontal, []);

        Assert.Empty(scheduler.FindAll(".lyra-scheduler-grid__col--next-day"));
    }

    [Fact]
    public void AnAppointmentRemovedFromTheItemsBeforeTheClick_IsNotReported_NotPickedUp_AndNotDragged()
    {
        var items = new List<LyraSchedulerAppointment>
        {
            new("a", "Revue", Monday.AddHours(9), Monday.AddHours(10)),
            new("b", "Comité", Monday.AddHours(10), Monday.AddHours(11)),
            new("c", "Appel", Monday.AddHours(8), Monday.AddHours(9))
        };
        var clicked = new List<string>();
        LyraSchedulerAppointmentMove? moved = null;
        var scheduler = Render<LyraScheduler>(parameters => parameters
            .MorningWeekInTheHostCulture(items)
            .Add(component => component.OnAppointmentClick, (LyraSchedulerAppointment appointment) => clicked.Add(appointment.Id))
            .Add(component => component.OnAppointmentMove, (LyraSchedulerAppointmentMove move) => moved = move));
        var open = scheduler.Find("[data-lyra-scheduler-appointment='a'] .lyra-scheduler__open");
        var pickUp = scheduler.Find("[data-lyra-scheduler-appointment='b'] .lyra-scheduler__move");
        var dragged = scheduler.Find("[data-lyra-scheduler-appointment='c']");

        // The list changes under the scheduler without a new render: each handler still holds its old appointment.
        items.RemoveAt(0);
        open.Click();
        items.RemoveAt(0);
        pickUp.Click();
        items.RemoveAt(0);
        dragged.DragStart();
        scheduler.GridCell(LyraOrientation.Vertical, 2, 2).Drop();

        Assert.Empty(clicked);
        Assert.Empty(scheduler.FindAll(".lyra-scheduler__place"));
        Assert.Null(moved);
    }

    [Fact]
    public void Horizontal_MarksTheRowOfTodayAndOnlyThatRow()
    {
        Services.AddSingleton<TimeProvider>(new FixedTimeProvider(Monday.AddDays(1).AddHours(10)));

        var scheduler = RenderWeek(LyraOrientation.Horizontal, []);

        var rows = scheduler.FindAll(".lyra-scheduler-grid__table tbody tr");
        Assert.Equal("date", rows[1].QuerySelector("th")!.GetAttribute("aria-current"));
        Assert.Contains("lyra-scheduler-grid__day--today", rows[1].QuerySelector("th")!.ClassList);
        Assert.Equal([1], rows.Select((row, index) => (row, index)).Where(item => item.row.QuerySelector("th")!.HasAttribute("aria-current")).Select(item => item.index));
    }
}
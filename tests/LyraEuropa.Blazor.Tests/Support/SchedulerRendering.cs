using System.Globalization;
using AngleSharp.Dom;
using Bunit;
using LyraEuropa.Blazor.Components;

namespace LyraEuropa.Blazor.Tests;

/// <summary>The parameters the scheduler test classes start from: Monday 8 June 2026, in UTC.</summary>
internal static class SchedulerRendering
{
    public static readonly DateTimeOffset Monday = new(2026, 6, 8, 0, 0, 0, TimeSpan.Zero);

    /// <summary>The scheduler on <paramref name="date"/>, in UTC, in <paramref name="view"/> and <paramref name="culture"/>.</summary>
    public static ComponentParameterCollectionBuilder<LyraScheduler> InUtc(
        this ComponentParameterCollectionBuilder<LyraScheduler> parameters, DateTimeOffset date, LyraCalendarView view, CultureInfo culture) =>
        parameters
            .Add(component => component.Date, date)
            .Add(component => component.View, view)
            .Add(component => component.TimeZone, TimeZoneInfo.Utc)
            .Add(component => component.Culture, culture);

    /// <summary>A scheduler on <paramref name="date"/> in <paramref name="view"/> and <paramref name="timeZone"/>, its appointments asked of <paramref name="load"/>.</summary>
    public static ComponentParameterCollectionBuilder<LyraScheduler> Loading(
        this ComponentParameterCollectionBuilder<LyraScheduler> parameters, DateTimeOffset date, LyraCalendarView view, TimeZoneInfo timeZone,
        Func<DateTimeOffset, DateTimeOffset, CancellationToken, Task<IReadOnlyList<LyraSchedulerAppointment>>>? load) =>
        parameters
            .Add(component => component.Date, date)
            .Add(component => component.View, view)
            .Add(component => component.TimeZone, timeZone)
            .Add(component => component.Load, load);

    /// <summary>The scheduler on <see cref="Monday"/>, in UTC, in <paramref name="view"/> and <paramref name="culture"/>.</summary>
    public static ComponentParameterCollectionBuilder<LyraScheduler> OnMonday(
        this ComponentParameterCollectionBuilder<LyraScheduler> parameters, LyraCalendarView view, string culture = "fr-FR") =>
        parameters.InUtc(Monday, view, CultureInfo.GetCultureInfo(culture));

    /// <summary>The week of <see cref="Monday"/>, from 08:00 to 12:00, holding <paramref name="items"/>.</summary>
    public static ComponentParameterCollectionBuilder<LyraScheduler> MorningWeek(
        this ComponentParameterCollectionBuilder<LyraScheduler> parameters, IReadOnlyList<LyraSchedulerAppointment> items) =>
        parameters
            .MorningWeekInTheHostCulture(items)
            .Add(component => component.Culture, CultureInfo.GetCultureInfo("fr-FR"));

    /// <summary>The same week, in UTC, with no culture given: the scheduler takes the culture of the host.</summary>
    public static ComponentParameterCollectionBuilder<LyraScheduler> MorningWeekInTheHostCulture(
        this ComponentParameterCollectionBuilder<LyraScheduler> parameters, IReadOnlyList<LyraSchedulerAppointment> items) =>
        parameters
            .Add(component => component.Date, Monday)
            .Add(component => component.View, LyraCalendarView.Week)
            .Add(component => component.TimeZone, TimeZoneInfo.Utc)
            .Add(component => component.DayStart, new TimeOnly(8, 0))
            .Add(component => component.DayEnd, new TimeOnly(12, 0))
            .Add(component => component.Items, items);

    /// <summary>The grid cell of a day (0 is Monday) and a slot (0 is the first one), wherever the orientation puts it.</summary>
    public static IElement GridCell(this IRenderedComponent<LyraScheduler> scheduler, LyraOrientation orientation, int day, int slot)
    {
        var (row, column) = orientation == LyraOrientation.Horizontal ? (day, slot) : (slot, day);
        return scheduler.FindAll(".lyra-scheduler-grid__table tbody tr")[row].QuerySelectorAll("td")[column];
    }
}

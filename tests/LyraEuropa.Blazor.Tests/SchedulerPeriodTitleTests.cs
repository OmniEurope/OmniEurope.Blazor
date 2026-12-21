using System.Globalization;
using Bunit;
using LyraEuropa.Blazor.Components;

namespace LyraEuropa.Blazor.Tests;

/// <summary>The title of the period an <see cref="LyraScheduler"/> shows, asked with ShowPeriodTitle.</summary>
public sealed class SchedulerPeriodTitleTests : LyraBunitContext
{
    private IRenderedComponent<LyraScheduler> RenderScheduler(DateTimeOffset date, LyraCalendarView view, string culture, bool show = true) =>
        Render<LyraScheduler>(parameters => parameters
            .InUtc(date, view, CultureInfo.GetCultureInfo(culture))
            .Add(component => component.ShowPeriodTitle, show));

    private static DateTimeOffset On(int year, int month, int day) => new(year, month, day, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void WithoutShowPeriodTitle_TheHeaderHasNoTitle()
    {
        var scheduler = RenderScheduler(On(2026, 11, 3), LyraCalendarView.Week, "fr-FR", show: false);

        Assert.Empty(scheduler.FindAll(".lyra-scheduler__title"));
    }

    [Theory]
    [InlineData(LyraCalendarView.Day, 2026, 11, 3, "fr-FR", "mardi 3 novembre 2026")]
    [InlineData(LyraCalendarView.Month, 2026, 11, 3, "fr-FR", "novembre 2026")]
    [InlineData(LyraCalendarView.Week, 2026, 11, 3, "fr-FR", "2 au 8 novembre 2026")]
    [InlineData(LyraCalendarView.Week, 2026, 12, 2, "fr-FR", "30 novembre au 6 décembre 2026")]
    [InlineData(LyraCalendarView.Week, 2026, 12, 31, "fr-FR", "28 décembre 2026 au 3 janvier 2027")]
    [InlineData(LyraCalendarView.Day, 2026, 11, 3, "en-US", "Tuesday, November 3, 2026")]
    [InlineData(LyraCalendarView.Month, 2026, 11, 3, "en-US", "November 2026")]
    [InlineData(LyraCalendarView.Week, 2026, 11, 3, "en-US", "November 1 – 7, 2026")]
    [InlineData(LyraCalendarView.Week, 2026, 12, 2, "en-US", "November 29 – December 5, 2026")]
    [InlineData(LyraCalendarView.Week, 2026, 12, 31, "en-US", "December 27, 2026 – January 2, 2027")]
    [InlineData(LyraCalendarView.Week, 2026, 11, 3, "de-DE", "2. – 8. November 2026")]
    [InlineData(LyraCalendarView.Week, 2026, 11, 3, "es-ES", "2 – 8 de noviembre de 2026")]
    [InlineData(LyraCalendarView.Week, 2026, 12, 2, "es-ES", "30 de noviembre – 6 de diciembre de 2026")]
    [InlineData(LyraCalendarView.Week, 2026, 11, 3, "bg-BG", "2 – 8 ноември 2026 г.")]
    [InlineData(LyraCalendarView.Week, 2026, 11, 3, "hu-HU", "2. – 2026. november 8.")]
    [InlineData(LyraCalendarView.Week, 2026, 12, 2, "lt-LT", "lapkričio 30 d. – 2026 m. gruodžio 6 d.")]
    [InlineData(LyraCalendarView.Week, 2026, 12, 31, "lt-LT", "2026 m. gruodžio 28 d. – 2027 m. sausio 3 d.")]
    [InlineData(LyraCalendarView.Week, 2026, 12, 31, "da-DK", "den 28. december 2026 – den 3. januar 2027")]
    public void TheTitle_IsTheDay_TheWeek_OrTheMonth_InTheCultureOfTheScheduler(LyraCalendarView view, int year, int month, int day, string culture, string expected)
    {
        var scheduler = RenderScheduler(On(year, month, day), view, culture);

        var title = scheduler.Find(".lyra-scheduler__title");
        Assert.Equal(expected, title.TextContent);
        Assert.Equal("polite", title.GetAttribute("aria-live"));
    }

    private IRenderedComponent<LyraScheduler> RenderWeek(DateTimeOffset date, CultureInfo culture) =>
        Render<LyraScheduler>(parameters => parameters
            .InUtc(date, LyraCalendarView.Week, culture)
            .Add(component => component.ShowPeriodTitle, true));

    [Fact]
    public void AWeek_WhoseDaysShareNoWord_KeepsBothDaysWhole()
    {
        // A long date of the day alone: "26" and "1" share neither a head nor a tail.
        var culture = (CultureInfo)CultureInfo.GetCultureInfo("fr-FR").Clone();
        culture.DateTimeFormat.LongDatePattern = "%d";

        Assert.Equal("26 au 1", RenderWeek(On(2026, 10, 28), culture).Find(".lyra-scheduler__title").TextContent);
    }

    [Fact]
    public void AWeek_WhoseEndIsAllSharedWords_KeepsTheEndWhole()
    {
        // The end ("Y") is both the shared head and the shared tail of the start ("Y Y"): dropping its head would leave
        // nothing, so the end stays whole.
        var culture = (CultureInfo)CultureInfo.GetCultureInfo("fr-FR").Clone();
        var months = (string[])culture.DateTimeFormat.MonthNames.Clone();
        months[9] = "Y Y";
        months[10] = "Y";
        culture.DateTimeFormat.MonthNames = months;
        culture.DateTimeFormat.LongDatePattern = "MMMM";

        Assert.Equal("Y au Y", RenderWeek(On(2026, 10, 28), culture).Find(".lyra-scheduler__title").TextContent);
    }

    [Fact]
    public void AWeek_InACultureWhoseLongDateHasNoWeekday_KeepsItsPatternWhole()
    {
        var culture = (CultureInfo)CultureInfo.GetCultureInfo("fr-FR").Clone();
        culture.DateTimeFormat.LongDatePattern = "d MMMM yyyy";
        var scheduler = Render<LyraScheduler>(parameters => parameters
            .Add(component => component.Date, On(2026, 11, 3))
            .Add(component => component.View, LyraCalendarView.Week)
            .Add(component => component.TimeZone, TimeZoneInfo.Utc)
            .Add(component => component.Culture, culture)
            .Add(component => component.ShowPeriodTitle, true));

        Assert.Equal("2 au 8 novembre 2026", scheduler.Find(".lyra-scheduler__title").TextContent);
    }

    [Fact]
    public void TheTitle_FollowsTheNavigation()
    {
        var scheduler = RenderScheduler(On(2026, 11, 3), LyraCalendarView.Month, "fr-FR");

        scheduler.Find("button[aria-label='Période suivante']").Click();

        Assert.Equal("décembre 2026", scheduler.Find(".lyra-scheduler__title").TextContent);
    }

    [Fact]
    public void TheTitle_IsStyledInTheShippedSheet_WithoutInlineStyle()
    {
        var scheduler = RenderScheduler(On(2026, 11, 3), LyraCalendarView.Day, "fr-FR");

        Assert.Null(scheduler.Find(".lyra-scheduler__title").GetAttribute("style"));
        Assert.Equal("650", ShippedLookTests.Value(ShippedLookTests.Body(".lyra-scheduler__title"), "font-weight"));
    }
}

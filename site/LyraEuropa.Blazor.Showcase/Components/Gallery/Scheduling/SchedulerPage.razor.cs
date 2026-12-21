using System.Globalization;
using LyraEuropa.Blazor.Showcase.Resources.Gallery;

namespace LyraEuropa.Blazor.Showcase.Components.Gallery.Scheduling;

/// <summary>The Scheduler page: the view, culture, time grid, weekend and moves of a scheduler, with the date it is on.</summary>
public partial class SchedulerPage
{
    private const string French = "fr-FR";
    private const string English = "en-US";
    private const string German = "de-DE";

    [Inject]
    private IStringLocalizer<SchedulingStrings> Text { get; set; } = default!;

    private DateTimeOffset Anchor { get; set; } = Today;

    private LyraCalendarView View { get; set; } = LyraCalendarView.Week;

    /// <summary>The culture of the scheduler: the language of the page when the scheduler is offered in it.</summary>
    private string CultureName { get; set; } = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName switch
    {
        "fr" => French,
        "de" => German,
        _ => English
    };

    private bool MarkPastSlots { get; set; } = true;

    private bool ShowViewPicker { get; set; } = true;

    private bool IncludeWeekend { get; set; } = true;

    private bool TimeGrid { get; set; } = true;

    private bool Movable { get; set; } = true;

    private LyraSchedulerSlotHeight SlotHeight { get; set; } = LyraSchedulerSlotHeight.Standard;

    private LyraOrientation Orientation { get; set; } = LyraOrientation.Vertical;

    private bool ShowPeriodTitle { get; set; } = true;

    private static DateTimeOffset Today => new(DateTime.Today);

    private CultureInfo Culture => CultureInfo.GetCultureInfo(CultureName);

    private IReadOnlyList<LyraOption<LyraCalendarView>> ViewOptions =>
    [
        new(LyraCalendarView.Day, Text["SchedulerViewDay"]),
        new(LyraCalendarView.Week, Text["SchedulerViewWeek"]),
        new(LyraCalendarView.Month, Text["SchedulerViewMonth"])
    ];

    private IReadOnlyList<LyraOption<LyraSchedulerSlotHeight>> SlotHeightOptions =>
    [
        new(LyraSchedulerSlotHeight.Standard, Text["SchedulerSlotHeightStandard"]),
        new(LyraSchedulerSlotHeight.Compact, Text["SchedulerSlotHeightCompact"])
    ];

    private IReadOnlyList<LyraOption<LyraOrientation>> OrientationOptions =>
    [
        new(LyraOrientation.Vertical, Text["SchedulerOrientationVertical"]),
        new(LyraOrientation.Horizontal, Text["SchedulerOrientationHorizontal"])
    ];

    private IReadOnlyList<LyraOption<string>> CultureOptions =>
    [
        new(French, Text["SchedulerCultureFrench"]),
        new(English, Text["SchedulerCultureEnglish"]),
        new(German, Text["SchedulerCultureGerman"])
    ];

    private void BackToToday() => Anchor = Today;
}

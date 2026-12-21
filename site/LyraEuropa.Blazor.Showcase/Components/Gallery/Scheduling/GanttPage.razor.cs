using LyraEuropa.Blazor.Showcase.Resources.Gallery;

namespace LyraEuropa.Blazor.Showcase.Components.Gallery.Scheduling;

/// <summary>The Gantt page: the zoom, picker, groups, dependencies and today line of a Gantt chart, then two charts with a fixed zoom.</summary>
public partial class GanttPage
{
    [Inject]
    private IStringLocalizer<SchedulingStrings> Text { get; set; } = default!;

    private LyraCalendarView Scale { get; set; } = LyraCalendarView.Week;

    private bool ShowScalePicker { get; set; } = true;

    private bool ShowGroups { get; set; } = true;

    private bool ShowDependencies { get; set; } = true;

    private bool ShowToday { get; set; } = true;

    private IReadOnlyList<LyraOption<LyraCalendarView>> ScaleOptions =>
    [
        new(LyraCalendarView.Day, Text["GanttScaleDay"]),
        new(LyraCalendarView.Week, Text["GanttScaleWeek"]),
        new(LyraCalendarView.Month, Text["GanttScaleMonth"])
    ];
}

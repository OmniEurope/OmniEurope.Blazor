using LyraEuropa.Blazor.Showcase.Examples.Scheduling;
using LyraEuropa.Blazor.Showcase.Resources.Gallery;

namespace LyraEuropa.Blazor.Showcase.Components.Gallery.Scheduling;

/// <summary>The Timeline page: the side, date, titles, details, length and order of a timeline, then more timelines.</summary>
public partial class TimelinePage
{
    [Inject]
    private IStringLocalizer<SchedulingStrings> Text { get; set; } = default!;

    private TimelineDateMode DateMode { get; set; } = TimelineDateMode.Automatic;

    private LyraTimelineLayout Layout { get; set; } = LyraTimelineLayout.End;

    private bool ShowTitles { get; set; } = true;

    private bool ShowDetails { get; set; } = true;

    private double ItemCount { get; set; } = 5;

    private bool NewestFirst { get; set; }

    private IReadOnlyList<LyraOption<TimelineDateMode>> DateModeOptions =>
    [
        new(TimelineDateMode.Automatic, Text["TimelineDateAutomatic"]),
        new(TimelineDateMode.Relative, Text["TimelineDateRelative"]),
        new(TimelineDateMode.None, Text["TimelineDateNone"])
    ];

    private IReadOnlyList<LyraOption<LyraTimelineLayout>> LayoutOptions =>
    [
        new(LyraTimelineLayout.Start, Text["TimelineLayoutStart"]),
        new(LyraTimelineLayout.End, Text["TimelineLayoutEnd"]),
        new(LyraTimelineLayout.AlternateEnd, Text["TimelineLayoutAlternateEnd"]),
        new(LyraTimelineLayout.AlternateStart, Text["TimelineLayoutAlternateStart"])
    ];
}

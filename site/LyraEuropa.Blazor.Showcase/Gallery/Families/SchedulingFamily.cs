using LyraEuropa.Blazor.Showcase.Resources.Gallery;

namespace LyraEuropa.Blazor.Showcase.Gallery.Families;

/// <summary>The Scheduling family of the gallery: its pages, in menu order.</summary>
internal static class SchedulingFamily
{
    public static GalleryFamily Family { get; } = new("GalleryFamilyScheduling", LyraIconName.Timer, typeof(SchedulingStrings),
    [
        new("scheduler", "SchedulerTitle", "SchedulerDescription", LyraIconName.Timer,
            ["LyraScheduler", "LyraSchedulerOverlap"],
            [
                "Scheduling/SchedulerExample.razor", "Scheduling/SchedulerExample.razor.cs",
                "Scheduling/SchedulerNightExample.razor", "Scheduling/SchedulerNightExample.razor.cs"
            ]),
        new("timeline", "TimelineTitle", "TimelineDescription", LyraIconName.Path,
            ["LyraTimeline", "LyraTimelineItem"],
            [
                "Scheduling/TimelineExample.razor", "Scheduling/TimelineExample.razor.cs",
                "Scheduling/TimelineGalleryExample.razor", "Scheduling/TimelineGalleryExample.razor.cs",
                "Scheduling/TimelineDateMode.cs"
            ]),
        new("gantt", "GanttTitle", "GanttDescription", LyraIconName.Rows,
            ["LyraGantt"],
            [
                "Scheduling/GanttExample.razor", "Scheduling/GanttExample.razor.cs",
                "Scheduling/GanttFixedExample.razor", "Scheduling/GanttFixedExample.razor.cs",
                "Scheduling/GanttSampleTasks.cs"
            ]),
        new("step-timeline", "StepTimelineTitle", "StepTimelineDescription", LyraIconName.Path,
            ["LyraStepTimeline"],
            [
                "Scheduling/StepTimelineExample.razor", "Scheduling/StepTimelineExample.razor.cs",
                "Scheduling/StepTimelineOutcome.cs"
            ]),
        new("cron-editor", "CronEditorTitle", "CronEditorDescription", LyraIconName.Timer,
            ["LyraCronEditor"],
            [
                "Scheduling/CronEditorExample.razor", "Scheduling/CronEditorExample.razor.cs",
                "Scheduling/CronSchedulesExample.razor", "Scheduling/CronSchedulesExample.razor.cs"
            ])
    ]);
}

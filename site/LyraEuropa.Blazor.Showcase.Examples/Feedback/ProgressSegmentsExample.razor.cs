using LyraEuropa.Blazor.Components;

namespace LyraEuropa.Blazor.Showcase.Examples.Feedback;

/// <summary>A progress bar that stacks three values on one total, as a line and as a ring.</summary>
public partial class ProgressSegmentsExample
{
    private static readonly LyraProgressSegment[] Lesson =
    [
        new(12, "Discovered", LyraTone.Info),
        new(8, "Known", LyraTone.Accent),
        new(3, "Mastered", LyraTone.Success)
    ];
}

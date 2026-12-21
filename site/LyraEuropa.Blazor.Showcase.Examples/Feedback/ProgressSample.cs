using LyraEuropa.Blazor.Components;

namespace LyraEuropa.Blazor.Showcase.Examples.Feedback;

/// <summary>One gauge tone with a value and a name that suit its meaning.</summary>
/// <param name="Tone">The tone of the gauge.</param>
/// <param name="Value">The value, from 0 to 100.</param>
/// <param name="Label">The accessible name, also shown with the gauge.</param>
public sealed record ProgressSample(LyraTone Tone, double Value, string Label)
{
    /// <summary>The six tones, each with a sample that suits its meaning.</summary>
    public static IReadOnlyList<ProgressSample> All { get; } =
    [
        new(LyraTone.Accent, 62, "Upload"),
        new(LyraTone.Neutral, 40, "Indexing"),
        new(LyraTone.Info, 55, "Synchronisation"),
        new(LyraTone.Success, 88, "Files processed"),
        new(LyraTone.Warning, 76, "Quota nearly reached"),
        new(LyraTone.Danger, 12, "Import failures")
    ];
}

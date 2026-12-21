using LyraEuropa.Blazor.Components;

namespace LyraEuropa.Blazor.Showcase.Examples.Feedback;

/// <summary>Status badges at two widths and status strips in dots and in segments.</summary>
public partial class StatusExample
{
    private LyraStatusMap<string> BadgeMap { get; } = new LyraStatusMap<string>()
        .Add("ready", LyraTone.Success, "Ready", LyraIconName.CheckCircle)
        .Add("failed", LyraTone.Danger, "Failed", LyraIconName.Error);

    private LyraStatusMap<string> RunMap { get; } = new LyraStatusMap<string>()
        .Add("success", LyraTone.Success, "Succeeded")
        .Add("warning", LyraTone.Warning, "Warning")
        .Add("failure", LyraTone.Danger, "Failed");

    private IReadOnlyList<LyraStatusStripItem> Runs { get; } =
    [
        new() { Status = "success", Label = "Run 41 succeeded" },
        new() { Status = "warning", Label = "Run 42 finished with a warning" },
        new() { Status = "failure", Label = "Run 43 failed" }
    ];
}

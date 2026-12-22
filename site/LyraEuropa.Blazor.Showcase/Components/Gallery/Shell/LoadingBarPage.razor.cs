using LyraEuropa.Blazor.Showcase.Resources.Gallery;

namespace LyraEuropa.Blazor.Showcase.Components.Gallery.Shell;

/// <summary>The Loading bar page: the mode, the delay and the colour of a bar that follows the loading state.</summary>
public partial class LoadingBarPage
{
    /// <summary>The colours of the bar, each a class of the showcase stylesheet that redefines the bar's variable.</summary>
    private static readonly string[] Colors = ["accent", "success", "warning", "danger"];

    [Inject]
    private IStringLocalizer<ShellStrings> Text { get; set; } = default!;

    private LyraLoadingBarMode Mode { get; set; } = LyraLoadingBarMode.Sweep;

    private TimeSpan Delay { get; set; } = TimeSpan.FromMilliseconds(400);

    private string Color { get; set; } = Colors[0];

    /// <summary>The class set on the bar itself: the variable of the colour is declared there, not on an ancestor.</summary>
    private string BarClass => $"gallery-loading-bar-{Color}";

    private IReadOnlyList<LyraOption<LyraLoadingBarMode>> ModeOptions =>
    [
        new(LyraLoadingBarMode.Sweep, Text["LoadingBarModeSweep"]),
        new(LyraLoadingBarMode.Continuous, Text["LoadingBarModeContinuous"])
    ];

    private IReadOnlyList<LyraOption<TimeSpan>> DelayOptions =>
    [
        new(TimeSpan.Zero, Text["LoadingBarDelayNone"]),
        new(TimeSpan.FromMilliseconds(400), "400 ms"),
        new(TimeSpan.FromSeconds(1), "1 s")
    ];

    private IReadOnlyList<LyraOption<string>> ColorOptions =>
    [
        new(Colors[0], Text["LoadingBarColorAccent"]),
        new(Colors[1], Text["LoadingBarColorSuccess"]),
        new(Colors[2], Text["LoadingBarColorWarning"]),
        new(Colors[3], Text["LoadingBarColorDanger"])
    ];
}

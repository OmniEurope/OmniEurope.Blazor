using System.Globalization;
using LyraEuropa.Blazor.Showcase.Resources.Gallery;

namespace LyraEuropa.Blazor.Showcase.Components.Gallery.Shell;

/// <summary>The Tooltips page: placement, width and delay of a tooltip, then its variants and the title attribute.</summary>
public partial class TooltipsPage
{
    [Inject]
    private IStringLocalizer<ShellStrings> Text { get; set; } = default!;

    private LyraTooltipTracking Tracking { get; set; } = LyraTooltipTracking.Pinned;

    private LyraTooltipWidth Width { get; set; } = LyraTooltipWidth.Standard;

    /// <summary>The delay as the slider writes it; 300 ms is the delay of the package.</summary>
    private double DelayMilliseconds { get; set; } = 300;

    private TimeSpan Delay => TimeSpan.FromMilliseconds(DelayMilliseconds);

    private string FormatDelay(double milliseconds) =>
        string.Format(CultureInfo.CurrentCulture, Text["TooltipsDelayValue"], milliseconds.ToString("0", CultureInfo.CurrentCulture));

    private IReadOnlyList<LyraOption<LyraTooltipTracking>> TrackingOptions =>
    [
        new(LyraTooltipTracking.Pointer, Text["TooltipsTrackingPointer"]),
        new(LyraTooltipTracking.Pinned, Text["TooltipsTrackingPinned"])
    ];

    private IReadOnlyList<LyraOption<LyraTooltipWidth>> WidthOptions =>
    [
        new(LyraTooltipWidth.Standard, Text["TooltipsWidthStandard"]),
        new(LyraTooltipWidth.Narrow, Text["TooltipsWidthNarrow"]),
        new(LyraTooltipWidth.Wide, Text["TooltipsWidthWide"])
    ];
}

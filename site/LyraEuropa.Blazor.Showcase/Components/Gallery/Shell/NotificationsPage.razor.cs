using LyraEuropa.Blazor.Showcase.Resources.Gallery;

namespace LyraEuropa.Blazor.Showcase.Components.Gallery.Shell;

/// <summary>The Notifications page: the options of a notification stack, then the card itself placed by hand.</summary>
public partial class NotificationsPage
{
    [Inject]
    private IStringLocalizer<ShellStrings> Text { get; set; } = default!;

    private LyraNotificationPlacement Placement { get; set; } = LyraNotificationPlacement.BottomEnd;

    private bool ShowCountdown { get; set; } = true;

    private bool Dismissible { get; set; } = true;

    private bool Group { get; set; }

    private IReadOnlyList<LyraOption<LyraNotificationPlacement>> PlacementOptions =>
    [
        new(LyraNotificationPlacement.TopStart, Text["NotificationsPlacementTopStart"]),
        new(LyraNotificationPlacement.TopCenter, Text["NotificationsPlacementTopCenter"]),
        new(LyraNotificationPlacement.TopEnd, Text["NotificationsPlacementTopEnd"]),
        new(LyraNotificationPlacement.BottomStart, Text["NotificationsPlacementBottomStart"]),
        new(LyraNotificationPlacement.BottomCenter, Text["NotificationsPlacementBottomCenter"]),
        new(LyraNotificationPlacement.BottomEnd, Text["NotificationsPlacementBottomEnd"])
    ];
}

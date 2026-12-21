using LyraEuropa.Blazor.Showcase.Resources.Gallery;

namespace LyraEuropa.Blazor.Showcase.Components.Gallery.Shell;

/// <summary>The Side menu page: a miniature shell whose sidebar settings change only the preview.</summary>
public partial class SidebarPage
{
    [Inject]
    private IStringLocalizer<ShellStrings> Text { get; set; } = default!;

    private LyraSidebarPlacement Placement { get; set; } = LyraSidebarPlacement.Start;

    private LyraPanelMenuDisplay Display { get; set; } = LyraPanelMenuDisplay.IconAndText;

    private LyraSidebarReveal Reveal { get; set; } = LyraSidebarReveal.Push;

    private LyraSidebarTransition Transition { get; set; } = LyraSidebarTransition.Smooth;

    /// <summary>The veil behind a floating menu, kept inside the preview by the containment of its stage.</summary>
    private bool Backdrop { get; set; } = true;

    private LyraSidebarCollapse Collapse { get; set; } = LyraSidebarCollapse.Icons;

    private IReadOnlyList<LyraOption<LyraSidebarPlacement>> PlacementOptions =>
    [
        new(LyraSidebarPlacement.Start, Text["SidebarPlacementStart"]),
        new(LyraSidebarPlacement.End, Text["SidebarPlacementEnd"])
    ];

    private IReadOnlyList<LyraOption<LyraPanelMenuDisplay>> DisplayOptions =>
    [
        new(LyraPanelMenuDisplay.IconAndText, Text["SidebarDisplayIconAndText"]),
        new(LyraPanelMenuDisplay.Icon, Text["SidebarDisplayIconOnly"])
    ];

    private IReadOnlyList<LyraOption<LyraSidebarReveal>> RevealOptions =>
    [
        new(LyraSidebarReveal.Push, Text["SidebarRevealPush"]),
        new(LyraSidebarReveal.Overlay, Text["SidebarRevealOverlay"])
    ];

    private IReadOnlyList<LyraOption<LyraSidebarTransition>> TransitionOptions =>
    [
        new(LyraSidebarTransition.Instant, Text["SidebarTransitionInstant"]),
        new(LyraSidebarTransition.Smooth, Text["SidebarTransitionSmooth"])
    ];

    private IReadOnlyList<LyraOption<LyraSidebarCollapse>> CollapseOptions =>
    [
        new(LyraSidebarCollapse.Hidden, Text["SidebarCollapseHidden"]),
        new(LyraSidebarCollapse.Icons, Text["SidebarCollapseIcons"])
    ];
}

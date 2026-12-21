using LyraEuropa.Blazor.Showcase.Resources.Gallery;

namespace LyraEuropa.Blazor.Showcase.Components.Gallery.Overlays;

/// <summary>The Popover page: two anchored panels, their placement, trigger variant and size as settings.</summary>
public partial class PopoverPage
{
    [Inject]
    private IStringLocalizer<OverlaysStrings> Text { get; set; } = default!;

    private LyraPopoverPlacement Placement { get; set; } = LyraPopoverPlacement.BottomEnd;

    private LyraButtonVariant Variant { get; set; } = LyraButtonVariant.Ghost;

    private LyraControlSize Size { get; set; } = LyraControlSize.Medium;

    private bool Disabled { get; set; }

    private IReadOnlyList<LyraOption<LyraControlSize>> SizeOptions =>
    [
        new(LyraControlSize.Small, Text["PopoverSizeSmall"]),
        new(LyraControlSize.Medium, Text["PopoverSizeMedium"]),
        new(LyraControlSize.Large, Text["PopoverSizeLarge"])
    ];

    private IReadOnlyList<LyraOption<LyraPopoverPlacement>> PlacementOptions =>
    [
        new(LyraPopoverPlacement.BottomEnd, Text["PopoverPlacementEnd"]),
        new(LyraPopoverPlacement.BottomStart, Text["PopoverPlacementStart"])
    ];

    private IReadOnlyList<LyraOption<LyraButtonVariant>> VariantOptions =>
    [
        new(LyraButtonVariant.Ghost, Text["PopoverVariantGhost"]),
        new(LyraButtonVariant.Secondary, Text["PopoverVariantSecondary"]),
        new(LyraButtonVariant.Primary, Text["PopoverVariantPrimary"])
    ];
}

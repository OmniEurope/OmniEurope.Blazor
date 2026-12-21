using LyraEuropa.Blazor.Showcase.Resources.Gallery;

namespace LyraEuropa.Blazor.Showcase.Components.Gallery.Overlays;

/// <summary>The Overflow menu page: the three-dot menu of each row of a list, its trigger and entries as settings.</summary>
public partial class OverflowMenuPage
{
    [Inject]
    private IStringLocalizer<OverlaysStrings> Text { get; set; } = default!;

    private LyraControlSize Size { get; set; } = LyraControlSize.Medium;

    private bool Disabled { get; set; }

    private bool ShowDelete { get; set; } = true;

    private bool DisableRename { get; set; }

    private IReadOnlyList<LyraOption<LyraControlSize>> SizeOptions =>
    [
        new(LyraControlSize.Small, Text["OverflowMenuSizeSmall"]),
        new(LyraControlSize.Medium, Text["OverflowMenuSizeMedium"]),
        new(LyraControlSize.Large, Text["OverflowMenuSizeLarge"])
    ];
}

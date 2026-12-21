using Microsoft.AspNetCore.Components;
using LyraEuropa.Blazor.Components;

namespace LyraEuropa.Blazor.Showcase.Examples.Overlays;

/// <summary>Two popovers whose placement, trigger variant and size are parameters.</summary>
public partial class PopoverExample
{
    /// <summary>Where the panel opens relative to its button.</summary>
    [Parameter]
    public LyraPopoverPlacement Placement { get; set; } = LyraPopoverPlacement.BottomEnd;

    /// <summary>The variant of the trigger button.</summary>
    [Parameter]
    public LyraButtonVariant Variant { get; set; } = LyraButtonVariant.Ghost;

    /// <summary>The size of the trigger button.</summary>
    [Parameter]
    public LyraControlSize Size { get; set; } = LyraControlSize.Medium;

    /// <summary>Whether the triggers are inactive: the panels do not open.</summary>
    [Parameter]
    public bool Disabled { get; set; }

    private string? Last { get; set; }
}

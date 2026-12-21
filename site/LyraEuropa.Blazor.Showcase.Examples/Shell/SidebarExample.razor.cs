using Microsoft.AspNetCore.Components;
using LyraEuropa.Blazor.Components;

namespace LyraEuropa.Blazor.Showcase.Examples.Shell;

/// <summary>A miniature application shell whose sidebar placement, rendering, opening, collapse and motion are parameters.</summary>
public partial class SidebarExample
{
    /// <summary>The side of the shell the menu sits on.</summary>
    [Parameter]
    public LyraSidebarPlacement Placement { get; set; } = LyraSidebarPlacement.Start;

    /// <summary>Whether the menu shows its icons with their text, or the icons alone.</summary>
    [Parameter]
    public LyraPanelMenuDisplay Display { get; set; } = LyraPanelMenuDisplay.IconAndText;

    /// <summary>Whether opening pushes the content aside or floats over it.</summary>
    [Parameter]
    public LyraSidebarReveal Reveal { get; set; } = LyraSidebarReveal.Push;

    /// <summary>How a pushing menu opens and closes: at once, or sliding.</summary>
    [Parameter]
    public LyraSidebarTransition Transition { get; set; } = LyraSidebarTransition.Smooth;

    /// <summary>Whether a floating menu dims the content behind it; a click on the veil closes the menu.</summary>
    [Parameter]
    public bool Backdrop { get; set; } = true;

    /// <summary>Whether a closed menu leaves a rail of icons or disappears.</summary>
    [Parameter]
    public LyraSidebarCollapse Collapse { get; set; } = LyraSidebarCollapse.Icons;

    private bool MenuOpen { get; set; } = true;
}

using LyraEuropa.Blazor.Components;

namespace LyraEuropa.Blazor.Showcase.Examples.Actions;

/// <summary>The toggle button at its three sizes, with a label and as an icon-only square.</summary>
public partial class ToggleSizesExample
{
    private static readonly LyraControlSize[] Sizes = [LyraControlSize.Small, LyraControlSize.Medium, LyraControlSize.Large];

    private bool Pinned { get; set; }
}

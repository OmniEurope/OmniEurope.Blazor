using Microsoft.AspNetCore.Components;
using LyraEuropa.Blazor.Components;

namespace LyraEuropa.Blazor.Showcase.Examples.Actions;

/// <summary>Every button variant at every size, with a label or as an icon-only square.</summary>
public partial class ButtonSizesExample
{
    /// <summary>The three sizes, smallest first.</summary>
    private static readonly LyraControlSize[] Sizes = [LyraControlSize.Small, LyraControlSize.Medium, LyraControlSize.Large];

    /// <summary>Whether the buttons show their icon alone.</summary>
    [Parameter]
    public bool IconOnly { get; set; }

    private int ClickCount { get; set; }

    private void CountClick() => ClickCount++;
}

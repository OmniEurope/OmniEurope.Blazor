using Microsoft.AspNetCore.Components;
using LyraEuropa.Blazor.Components;

namespace LyraEuropa.Blazor.Showcase.Examples.Foundations;

/// <summary>One icon at each of the three sizes.</summary>
public partial class IconSizesExample
{
    private static readonly LyraControlSize[] Sizes = Enum.GetValues<LyraControlSize>();

    /// <summary>The icon shown at every size.</summary>
    [Parameter]
    public LyraIconName Name { get; set; } = LyraIconName.Star;
}

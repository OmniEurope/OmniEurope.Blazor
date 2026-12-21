using LyraEuropa.Blazor.Components;

namespace LyraEuropa.Blazor.Showcase.Examples.Layout;

/// <summary>The six values of the spacing scale, each applied to a row of three blocks.</summary>
public partial class StackGapsExample
{
    private static readonly LyraSpacing[] Gaps =
    [
        LyraSpacing.None,
        LyraSpacing.XSmall,
        LyraSpacing.Small,
        LyraSpacing.Medium,
        LyraSpacing.Large,
        LyraSpacing.ExtraLarge
    ];
}

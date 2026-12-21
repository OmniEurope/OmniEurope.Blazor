using LyraEuropa.Blazor.Components;

namespace LyraEuropa.Blazor.Showcase.Examples.Layout;

/// <summary>Two badges in a row, once per value of the spacing scale.</summary>
public partial class RowGapsExample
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

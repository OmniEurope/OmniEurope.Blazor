using LyraEuropa.Blazor.Components;

namespace LyraEuropa.Blazor.Showcase.Examples.Layout;

/// <summary>The vertical alignments of a row, each applied to three columns of unequal heights.</summary>
public partial class RowAlignmentsExample
{
    private static readonly LyraAlignment[] Alignments =
    [
        LyraAlignment.Start,
        LyraAlignment.Center,
        LyraAlignment.End,
        LyraAlignment.Stretch
    ];
}

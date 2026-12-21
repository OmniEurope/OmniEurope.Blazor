using LyraEuropa.Blazor.Components;

namespace LyraEuropa.Blazor.Showcase.Examples.Layout;

/// <summary>The alignments of a horizontal stack, each applied to three blocks of unequal heights.</summary>
public partial class StackAlignmentsExample
{
    private static readonly LyraAlignment[] Alignments =
    [
        LyraAlignment.Start,
        LyraAlignment.Center,
        LyraAlignment.End,
        LyraAlignment.Stretch
    ];
}

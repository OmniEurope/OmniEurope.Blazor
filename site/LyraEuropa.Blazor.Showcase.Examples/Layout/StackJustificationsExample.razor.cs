using LyraEuropa.Blazor.Components;

namespace LyraEuropa.Blazor.Showcase.Examples.Layout;

/// <summary>The distributions of a horizontal stack, each applied to three blocks.</summary>
public partial class StackJustificationsExample
{
    private static readonly LyraJustification[] Justifications =
    [
        LyraJustification.Start,
        LyraJustification.Center,
        LyraJustification.End,
        LyraJustification.Between
    ];
}

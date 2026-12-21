using LyraEuropa.Blazor.Components;

namespace LyraEuropa.Blazor.Showcase.Examples.Layout;

/// <summary>The three overflow behaviours of a horizontal stack, each in a column too narrow for five buttons.</summary>
public partial class StackOverflowExample
{
    private static readonly LyraStackOverflow[] Overflows =
    [
        LyraStackOverflow.None,
        LyraStackOverflow.Scroll,
        LyraStackOverflow.Collapse
    ];
}

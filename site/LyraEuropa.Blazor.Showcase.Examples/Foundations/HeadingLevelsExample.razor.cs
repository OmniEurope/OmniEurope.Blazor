using LyraEuropa.Blazor.Components;

namespace LyraEuropa.Blazor.Showcase.Examples.Foundations;

/// <summary>Every heading level, with the tag it renders.</summary>
public partial class HeadingLevelsExample
{
    private static readonly LyraHeadingLevel[] Levels =
    [
        LyraHeadingLevel.H1, LyraHeadingLevel.H2, LyraHeadingLevel.H3,
        LyraHeadingLevel.H4, LyraHeadingLevel.H5, LyraHeadingLevel.H6
    ];
}

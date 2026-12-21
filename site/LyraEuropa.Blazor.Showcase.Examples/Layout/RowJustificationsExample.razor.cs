using LyraEuropa.Blazor.Components;

namespace LyraEuropa.Blazor.Showcase.Examples.Layout;

/// <summary>The distributions of a row, each applied to two columns that leave half of it free.</summary>
public partial class RowJustificationsExample
{
    private static readonly LyraJustification[] Justifications =
    [
        LyraJustification.Start,
        LyraJustification.Center,
        LyraJustification.End,
        LyraJustification.Between
    ];
}

using LyraEuropa.Blazor.Components;

namespace LyraEuropa.Blazor.Showcase.Examples.Foundations;

/// <summary>Every tone in every fill, and a row of counters.</summary>
public partial class BadgeMatrixExample
{
    private static readonly LyraTone[] Tones = Enum.GetValues<LyraTone>();

    private static readonly LyraFill[] Fills = Enum.GetValues<LyraFill>();

    // One digit, then two, three, four and five: the badge widens with the count and never goes under a square.
    private static int CounterFor(LyraTone tone) => (int)Math.Pow(5, (int)tone);
}

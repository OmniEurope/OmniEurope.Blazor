
namespace LyraEuropa.Blazor.Components;

/// <summary>
/// The suffix a spacing takes in a modifier class, the same as its token in the stylesheet
/// (<c>--lyra-space-xs</c> to <c>--lyra-space-xl</c>): <c>lyra-stack--gap-sm</c> reads
/// <c>var(--lyra-space-sm)</c>.
/// </summary>
internal static class LyraSpacingTokens
{
    /// <summary>The token suffix of <paramref name="spacing"/>: <c>none</c>, <c>xs</c>, <c>sm</c>, <c>md</c>, <c>lg</c> or <c>xl</c>.</summary>
    internal static string Suffix(LyraSpacing spacing) => spacing switch
    {
        LyraSpacing.None => "none",
        LyraSpacing.XSmall => "xs",
        LyraSpacing.Small => "sm",
        LyraSpacing.Large => "lg",
        LyraSpacing.ExtraLarge => "xl",
        _ => "md"
    };
}

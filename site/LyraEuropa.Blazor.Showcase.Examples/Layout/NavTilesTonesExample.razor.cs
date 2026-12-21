using LyraEuropa.Blazor.Components;

namespace LyraEuropa.Blazor.Showcase.Examples.Layout;

/// <summary>One navigation tile per tone.</summary>
public partial class NavTilesTonesExample
{
    private static readonly LyraTone[] Tones =
        [LyraTone.Neutral, LyraTone.Accent, LyraTone.Info, LyraTone.Success, LyraTone.Warning, LyraTone.Danger];
}

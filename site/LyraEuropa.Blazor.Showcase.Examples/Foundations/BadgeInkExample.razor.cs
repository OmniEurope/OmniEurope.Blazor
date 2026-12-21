using LyraEuropa.Blazor.Components;

namespace LyraEuropa.Blazor.Showcase.Examples.Foundations;

/// <summary>Every tone with each ink of the solid badge.</summary>
public partial class BadgeInkExample
{
    private static readonly LyraTone[] Tones = Enum.GetValues<LyraTone>();

    private static readonly LyraBadgeInk[] Inks = [LyraBadgeInk.White, LyraBadgeInk.WhiteOutlined, LyraBadgeInk.Black];
}

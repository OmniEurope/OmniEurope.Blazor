using LyraEuropa.Blazor.Components;

namespace LyraEuropa.Blazor.Showcase.Examples.Foundations;

/// <summary>The words the badge examples show for a tone, a fill and an ink, instead of the names of the enumerations.</summary>
public static class BadgeLabels
{
    /// <summary>The word for a tone, as the row of a matrix reads it.</summary>
    public static string ToneOf(LyraTone tone) => tone switch
    {
        LyraTone.Accent => "Accent",
        LyraTone.Info => "Information",
        LyraTone.Success => "Success",
        LyraTone.Warning => "Warning",
        LyraTone.Danger => "Danger",
        _ => "Neutral"
    };

    /// <summary>The word for a fill.</summary>
    public static string FillOf(LyraFill fill) => fill switch
    {
        LyraFill.Solid => "Solid",
        LyraFill.Outline => "Outline",
        _ => "Tonal"
    };

    /// <summary>The word for a corner shape.</summary>
    public static string ShapeOf(LyraBadgeShape shape) => shape switch
    {
        LyraBadgeShape.Rounded => "Rounded",
        LyraBadgeShape.Square => "Square",
        _ => "Pill"
    };

    /// <summary>The word for a badge size.</summary>
    public static string SizeOf(LyraControlSize size) => size switch
    {
        LyraControlSize.Small => "Small",
        LyraControlSize.Large => "Large",
        _ => "Medium"
    };

    /// <summary>The words for an ink of the solid badge.</summary>
    public static string InkOf(LyraBadgeInk ink) => ink switch
    {
        LyraBadgeInk.WhiteOutlined => "White, outlined",
        LyraBadgeInk.Black => "Black",
        _ => "White"
    };
}

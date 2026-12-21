using Microsoft.AspNetCore.Components;
using LyraEuropa.Blazor.Components;

namespace LyraEuropa.Blazor.Showcase.Examples.Foundations;

/// <summary>One nested theme scope whose every setting is a parameter, holding the sample screen.</summary>
public partial class ThemeScopeExample
{
    /// <summary>Light, dark, or following the system.</summary>
    [Parameter]
    public LyraAppearance Appearance { get; set; } = LyraAppearance.Dark;

    /// <summary>Spacing and control height of the scope.</summary>
    [Parameter]
    public LyraDensity Density { get; set; } = LyraDensity.Comfortable;

    /// <summary>The theme that gives the shape, or null for the shipped one.</summary>
    [Parameter]
    public LyraThemePreset? Preset { get; set; }

    /// <summary>The palette that gives the colours, or null for the palette of the theme.</summary>
    [Parameter]
    public LyraThemePalette? Palette { get; set; }

    /// <summary>The font of the scope, or null for the one the theme is drawn with.</summary>
    [Parameter]
    public LyraThemeFont? Font { get; set; }

    /// <summary>The backdrop the theme is drawn over, or null for its own.</summary>
    [Parameter]
    public LyraThemeBackdrop? Backdrop { get; set; }

    /// <summary>Whether a backdrop that moves may move; only some backdrops do.</summary>
    [Parameter]
    public bool BackdropMotion { get; set; } = true;

    /// <summary>Whether the content takes the whole width instead of the centred column.</summary>
    [Parameter]
    public bool FullWidth { get; set; }
}

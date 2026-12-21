using Microsoft.AspNetCore.Components;
using LyraEuropa.Blazor.Components;

namespace LyraEuropa.Blazor.Showcase.Examples.Foundations;

/// <summary>The sample screen in one scope per appearance, or one scope per density.</summary>
public partial class ThemeScopesExample
{
    private static readonly LyraAppearance[] Appearances = Enum.GetValues<LyraAppearance>();

    private static readonly LyraDensity[] Densities = Enum.GetValues<LyraDensity>();

    /// <summary>Whether the scopes vary by density (the appearance given is then shared) rather than by appearance.</summary>
    [Parameter]
    public bool ByDensity { get; set; }

    /// <summary>The appearance every scope wears when they vary by density.</summary>
    [Parameter]
    public LyraAppearance Appearance { get; set; } = LyraAppearance.Dark;

    /// <summary>The theme every scope wears, or null for the shipped one.</summary>
    [Parameter]
    public LyraThemePreset? Preset { get; set; }

    /// <summary>The palette every scope wears, or null for the palette of the theme.</summary>
    [Parameter]
    public LyraThemePalette? Palette { get; set; }
}

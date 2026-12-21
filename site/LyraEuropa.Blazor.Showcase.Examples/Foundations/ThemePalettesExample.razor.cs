using Microsoft.AspNetCore.Components;
using LyraEuropa.Blazor.Components;

namespace LyraEuropa.Blazor.Showcase.Examples.Foundations;

/// <summary>Every palette of the catalogue as a selectable tile, each laid over the theme given.</summary>
public partial class ThemePalettesExample
{
    private LyraThemePalette? _picked;

    /// <summary>The theme every tile keeps the shape of; null is the first one of the catalogue.</summary>
    [Parameter]
    public LyraThemePreset? Preset { get; set; }

    /// <summary>The palette in force; null picks the palette the theme comes with.</summary>
    [Parameter]
    public LyraThemePalette? Palette { get; set; }

    /// <summary>Raised with the palette picked.</summary>
    [Parameter]
    public EventCallback<LyraThemePalette> PaletteChanged { get; set; }

    /// <summary>The half of the look the tiles show.</summary>
    [Parameter]
    public LyraAppearance Appearance { get; set; } = LyraAppearance.Light;

    private LyraThemePalette Own => LyraThemePresets.DefaultPaletteFor(Preset);

    private LyraThemePalette Selected => Palette ?? _picked ?? Own;

    private string TitleOf(LyraThemePalette palette) =>
        ReferenceEquals(palette, Own) ? $"{palette.Name} (default)" : palette.Name;

    private Task SelectAsync(LyraThemePalette palette)
    {
        _picked = palette;
        return PaletteChanged.InvokeAsync(palette);
    }
}

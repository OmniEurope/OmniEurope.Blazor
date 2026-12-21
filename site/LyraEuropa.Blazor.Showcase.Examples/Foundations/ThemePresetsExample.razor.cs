using Microsoft.AspNetCore.Components;
using LyraEuropa.Blazor.Components;

namespace LyraEuropa.Blazor.Showcase.Examples.Foundations;

/// <summary>Every theme of the catalogue as a selectable tile, each painted with the palette given.</summary>
public partial class ThemePresetsExample
{
    private LyraThemePreset? _picked;

    /// <summary>The theme in force; null picks the first one of the catalogue.</summary>
    [Parameter]
    public LyraThemePreset? Preset { get; set; }

    /// <summary>Raised with the theme picked.</summary>
    [Parameter]
    public EventCallback<LyraThemePreset> PresetChanged { get; set; }

    /// <summary>The palette every tile wears, or null for the palette each theme comes with.</summary>
    [Parameter]
    public LyraThemePalette? Palette { get; set; }

    /// <summary>The half of the look the tiles show.</summary>
    [Parameter]
    public LyraAppearance Appearance { get; set; } = LyraAppearance.Light;

    private LyraThemePreset Selected => Preset ?? _picked ?? LyraThemePresets.All[0];

    private static string TitleOf(LyraThemePreset preset) =>
        ReferenceEquals(preset, LyraThemePresets.All[0]) ? $"{preset.Name} (default)" : preset.Name;

    private Task SelectAsync(LyraThemePreset preset)
    {
        _picked = preset;
        return PresetChanged.InvokeAsync(preset);
    }
}

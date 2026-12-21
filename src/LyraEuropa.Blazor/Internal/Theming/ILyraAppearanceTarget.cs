using Microsoft.AspNetCore.Components;

namespace LyraEuropa.Blazor.Components;

/// <summary>
/// The appearance parameters, values and change callbacks, of a component that may follow the user's
/// <see cref="LyraAppearanceState"/> (<see cref="LyraAppearanceSettings"/>, <see cref="LyraAppearanceWindow"/>):
/// what <see cref="AppearanceLink"/> reads and writes for it.
/// </summary>
internal interface ILyraAppearanceTarget : IHandleEvent
{
    LyraAppearance Appearance { get; set; }

    EventCallback<LyraAppearance> AppearanceChanged { get; set; }

    LyraThemePreset? Preset { get; set; }

    EventCallback<LyraThemePreset?> PresetChanged { get; set; }

    LyraThemePalette? Palette { get; set; }

    EventCallback<LyraThemePalette?> PaletteChanged { get; set; }

    LyraThemeFont? Font { get; set; }

    EventCallback<LyraThemeFont?> FontChanged { get; set; }

    LyraThemeBackdrop? Backdrop { get; set; }

    EventCallback<LyraThemeBackdrop?> BackdropChanged { get; set; }

    bool BackdropMotion { get; set; }

    EventCallback<bool> BackdropMotionChanged { get; set; }

    int TextSizeLevel { get; set; }

    EventCallback<int> TextSizeLevelChanged { get; set; }

    LyraDensity Density { get; set; }

    EventCallback<LyraDensity> DensityChanged { get; set; }

    int ControlSizeLevel { get; set; }

    EventCallback<int> ControlSizeLevelChanged { get; set; }

    bool FullWidth { get; set; }

    EventCallback<bool> FullWidthChanged { get; set; }
}

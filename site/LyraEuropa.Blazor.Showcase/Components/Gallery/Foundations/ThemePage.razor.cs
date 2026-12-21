using System.Globalization;
using LyraEuropa.Blazor.Showcase.Resources.Gallery;
using LyraEuropa.Blazor.Showcase.Theming;

namespace LyraEuropa.Blazor.Showcase.Components.Gallery.Foundations;

/// <summary>
/// The Theme page: the appearance of the whole showcase, bound to the showcase <see cref="ThemeState"/> (the package appearance state plus the customizer edits), and
/// what a theme scope does to a sample, nested so the look of the page stays the visitor's.
/// </summary>
public partial class ThemePage : IDisposable
{
    private static readonly LyraAppearance[] AllAppearances = Enum.GetValues<LyraAppearance>();

    private static readonly LyraDensity[] AllDensities = Enum.GetValues<LyraDensity>();

    [Inject]
    private IStringLocalizer<FoundationsStrings> Text { get; set; } = default!;

    [Inject]
    private ThemeState Look { get; set; } = default!;

    private LyraThemeFont? PreviewFont { get; set; }

    private bool PreviewFullWidth { get; set; }

    private bool WindowOpen { get; set; }

    /// <summary>The appearance of the nested preview scope, shared by the bar and by the toggle button.</summary>
    private LyraAppearance ScopeAppearance { get; set; } = LyraAppearance.Dark;

    private LyraDensity ScopeDensity { get; set; } = LyraDensity.Comfortable;

    /// <summary>The mode the showcase is drawn in, as the appearance the settings and the tiles speak.</summary>
    private LyraAppearance ModuleAppearance => Look.EffectiveMode;

    /// <summary>The palette as the settings expect it: null while it is the palette the theme comes with.</summary>
    private LyraThemePalette? PaletteSetting => Look.HasThemePalette ? null : Look.Palette;

    /// <summary>The icon of the appearance the toggle button switches to.</summary>
    private LyraIconName ScopeToggleIcon => ScopeAppearance == LyraAppearance.Dark ? LyraIconName.ThemeLight : LyraIconName.ThemeDark;

    private string CombinationCount => string.Format(
        CultureInfo.CurrentCulture,
        Text["ThemeCombinationsCount"].Value,
        LyraThemePresets.All.Count,
        LyraThemePalettes.All.Count,
        LyraThemePresets.All.Count * LyraThemePalettes.All.Count);

    private IReadOnlyList<LyraOption<LyraAppearance>> AppearanceOptions =>
        [.. AllAppearances.Select(appearance => new LyraOption<LyraAppearance>(appearance, AppearanceLabel(appearance)))];

    private IReadOnlyList<LyraOption<LyraDensity>> DensityOptions =>
        [.. AllDensities.Select(density => new LyraOption<LyraDensity>(density, DensityLabel(density)))];

    protected override void OnInitialized() => Look.Changed += OnLookChanged;

    public void Dispose()
    {
        Look.Changed -= OnLookChanged;
        GC.SuppressFinalize(this);
    }

    private void OnLookChanged() => InvokeAsync(StateHasChanged);

    private Task SetAppearanceAsync(LyraAppearance appearance) => Look.SetModeAsync(appearance);

    /// <summary>A theme picked in the settings or in the window; null is the first of the catalogue.</summary>
    private Task SetPresetAsync(LyraThemePreset? preset) => SelectPresetAsync(preset ?? LyraThemePresets.All[0]);

    private Task SelectPresetAsync(LyraThemePreset preset) => Look.SelectThemeAsync(preset);

    /// <summary>A palette picked in the settings or in the window; null returns to the palette of the theme.</summary>
    private Task SetPaletteAsync(LyraThemePalette? palette) =>
        palette is null ? Look.ResetPaletteAsync() : SelectPaletteAsync(palette);

    private Task SelectPaletteAsync(LyraThemePalette palette) => Look.SelectPaletteAsync(palette);

    private Task SetDensityAsync(LyraDensity density) => Look.SetDensityAsync(density);

    private Task SetBackdropMotionAsync(bool moves) => Look.SetBackdropMotionAsync(moves);

    /// <summary>A backdrop picked in the settings or in the window; null returns to the backdrop of the theme.</summary>
    private Task SetBackdropAsync(LyraThemeBackdrop? backdrop) => Look.SelectBackdropAsync(backdrop);

    private void SetFont(LyraThemeFont? font) => PreviewFont = font;

    private void SetFullWidth(bool fullWidth) => PreviewFullWidth = fullWidth;

    /// <summary>A named button that switches the preview scope between light and dark.</summary>
    private void ToggleScopeAppearance() =>
        ScopeAppearance = ScopeAppearance == LyraAppearance.Dark ? LyraAppearance.Light : LyraAppearance.Dark;

    private string AppearanceLabel(LyraAppearance appearance) => appearance switch
    {
        LyraAppearance.Light => Text["ThemeAppearanceLight"],
        LyraAppearance.Dark => Text["ThemeAppearanceDark"],
        _ => Text["ThemeAppearanceSystem"]
    };

    private string DensityLabel(LyraDensity density) => density switch
    {
        LyraDensity.Compact => Text["ThemeDensityCompact"],
        LyraDensity.Spacious => Text["ThemeDensitySpacious"],
        _ => Text["ThemeDensityComfortable"]
    };
}

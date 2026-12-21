namespace LyraEuropa.Blazor.Components;

/// <summary>
/// The light or dark mode of a theme, chosen by <see cref="LyraThemeScope.Appearance"/> and
/// <see cref="LyraAppearanceSettings"/>.
/// </summary>
public enum LyraAppearance
{
    /// <summary>Follows the light or dark setting of the system, as it changes.</summary>
    System,

    /// <summary>Always the light half of the theme.</summary>
    Light,

    /// <summary>Always the dark half of the theme.</summary>
    Dark
}

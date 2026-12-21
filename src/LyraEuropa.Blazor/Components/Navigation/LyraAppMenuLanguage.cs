namespace LyraEuropa.Blazor.Components;

/// <summary>A language offered by <see cref="LyraAppMenu"/>.</summary>
/// <param name="Code">The culture code the host applies (<c>fr</c>, <c>en-GB</c>...).</param>
/// <param name="Name">The name shown, in that language (English, Deutsch...).</param>
/// <param name="FlagSource">The image of its flag, shown when <see cref="LyraAppMenu.ShowFlags"/> is set; null for none.</param>
public sealed record LyraAppMenuLanguage(string Code, string Name, string? FlagSource = null);

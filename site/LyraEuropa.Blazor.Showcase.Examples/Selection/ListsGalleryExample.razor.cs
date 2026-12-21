using Microsoft.AspNetCore.Components;
using LyraEuropa.Blazor.Components;

namespace LyraEuropa.Blazor.Showcase.Examples.Selection;

/// <summary>List boxes and check box lists bound to an integer, to enumeration values and to strings, enabled or not.</summary>
public partial class ListsGalleryExample
{
    private static readonly IReadOnlyList<LyraOption<string>> CityOptions =
    [
        new("ams", "Amsterdam"),
        new("bru", "Brussels"),
        new("gand", "Ghent"),
        new("liege", "Liège"),
        new("lux", "Luxembourg"),
        new("par", "Paris")
    ];

    private static readonly IReadOnlyList<LyraOption<int>> YearOptions =
    [
        new(2022, "2022"),
        new(2023, "2023"),
        new(2024, "2024"),
        new(2025, "2025"),
        new(2026, "2026"),
        new(2027, "2027")
    ];

    private static readonly IReadOnlyList<LyraOption<LyraTone>> ToneOptions =
    [
        new(LyraTone.Neutral, "Neutral"),
        new(LyraTone.Accent, "Accent"),
        new(LyraTone.Success, "Success"),
        new(LyraTone.Warning, "Warning"),
        new(LyraTone.Danger, "Danger")
    ];

    /// <summary>Whether the certified copy stays visible but inert.</summary>
    [Parameter]
    public bool DisableOption { get; set; } = true;

    private int Year { get; set; } = 2026;

    private string FrozenCity { get; set; } = "gand";

    private IReadOnlyList<LyraTone> Tones { get; set; } = [LyraTone.Accent, LyraTone.Success];

    private IReadOnlyList<string> FrozenExtras { get; set; } = ["receipt", "copy"];

    private IReadOnlyList<LyraOption<string>> ExtraOptions => DeliveryExtras.Options(DisableOption);

    private static string Join<T>(IReadOnlyList<T> values) => values.Count == 0 ? "(none)" : string.Join(", ", values);
}

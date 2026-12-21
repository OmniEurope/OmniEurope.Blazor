using LyraEuropa.Blazor.Components;

namespace LyraEuropa.Blazor.Showcase.Examples.Selection;

/// <summary>Select bars bound to an enumeration, an integer and a boolean, and a disabled one.</summary>
public partial class SelectBarGalleryExample
{
    private static readonly int[] ZoomLevels = [50, 75, 100, 150, 200];

    private LyraDensity Density { get; set; } = LyraDensity.Comfortable;

    private int Zoom { get; set; } = 100;

    private bool Confirmed { get; set; } = true;

    private string FrozenPeriod { get; set; } = "week";

    private static IReadOnlyList<LyraOption<LyraDensity>> DensityOptions =>
    [
        new(LyraDensity.Compact, "Compact"),
        new(LyraDensity.Comfortable, "Comfortable"),
        new(LyraDensity.Spacious, "Spacious")
    ];

    private static IReadOnlyList<LyraOption<int>> ZoomOptions =>
    [
        .. ZoomLevels.Select(level => new LyraOption<int>(level, $"{level} %"))
    ];

    private static IReadOnlyList<LyraOption<bool>> YesNoOptions =>
    [
        new(true, "Yes"),
        new(false, "No")
    ];

    private static IReadOnlyList<LyraOption<string>> PeriodOptions =>
    [
        new("day", "Day"),
        new("week", "Week"),
        new("month", "Month")
    ];
}

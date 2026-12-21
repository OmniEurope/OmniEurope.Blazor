using LyraEuropa.Blazor.Components;

namespace LyraEuropa.Blazor.Showcase.Examples.Data;

/// <summary>The grid line choices the grid examples offer in their selector.</summary>
public static class DataGridLineOptions
{
    /// <summary>Every line setting, with its English label.</summary>
    public static IReadOnlyList<LyraOption<LyraDataGridLines>> All { get; } =
    [
        new(LyraDataGridLines.None, "None"),
        new(LyraDataGridLines.Horizontal, "Horizontal"),
        new(LyraDataGridLines.Vertical, "Vertical"),
        new(LyraDataGridLines.Both, "Both")
    ];
}

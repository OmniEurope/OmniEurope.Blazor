using LyraEuropa.Blazor.Components;

namespace LyraEuropa.Blazor.Showcase.Examples.Charts;

/// <summary>The distributions shared by the pie and donut chart examples.</summary>
public static class PieChartData
{
    /// <summary>Filings by channel.</summary>
    public static IReadOnlyList<LyraChartSlice> Channels { get; } =
    [
        new("Desk", 46),
        new("Mail", 28),
        new("Online", 19),
        new("Phone", 11),
        new("Other", 7)
    ];

    /// <summary>Files by country.</summary>
    public static IReadOnlyList<LyraChartSlice> Countries { get; } =
    [
        new("Belgium", 124),
        new("France", 187),
        new("Luxembourg", 63),
        new("Netherlands", 98),
        new("Germany", 141),
        new("Spain", 76)
    ];

    /// <summary>A disc made of one slice.</summary>
    public static IReadOnlyList<LyraChartSlice> SingleSlice { get; } = [new("Online", 100)];

    /// <summary>A disc made of two slices: what is done and what remains.</summary>
    public static IReadOnlyList<LyraChartSlice> TwoSlices { get; } = [new("Done", 72), new("Remaining", 28)];

    /// <summary>The origin of the files, for the examples that write the labels outside the disc.</summary>
    public static IReadOnlyList<LyraChartSlice> Origins { get; } =
    [
        new("Counter", 46),
        new("Post", 28),
        new("Online", 19),
        new("Other", 7)
    ];

    /// <summary>The floor space of a building by use, for the example whose names are longer than the room beside the ring.</summary>
    public static IReadOnlyList<LyraChartSlice> FloorSpace { get; } =
    [
        new("Open-plan offices", 34),
        new("Meeting rooms", 16),
        new("Archive storage", 9),
        new("Reception and visitor lobby", 11),
        new("Staff restaurant", 22),
        new("Workshop", 8)
    ];

    /// <summary>Projects per quality grade, for the examples that write a letter in each slice. The last grade is thin on purpose.</summary>
    public static IReadOnlyList<LyraChartSlice> Grades { get; } =
    [
        new("A", 14),
        new("B", 10),
        new("C", 6),
        new("D", 3),
        new("E", 2),
        new("F", 1)
    ];

    /// <summary>The slices of a distribution.</summary>
    /// <param name="dataset">The distribution.</param>
    /// <returns>Its slices.</returns>
    public static IReadOnlyList<LyraChartSlice> Of(PieDataset dataset) =>
        dataset == PieDataset.Channels ? Channels : Countries;
}

using System.Globalization;
using LyraEuropa.Blazor.Components;

namespace LyraEuropa.Blazor.Showcase.Examples.Charts;

/// <summary>Two years of running costs of three kinds, stacked by month, with the tooltip card of the chart.</summary>
public partial class ColumnChartCardExample
{
    private static readonly IReadOnlyList<string> Months =
        [.. Enumerable.Range(0, 24).Select(month => new DateOnly(2025, 1, 1).AddMonths(month).ToString("MM/yyyy", CultureInfo.InvariantCulture))];

    private static readonly IReadOnlyList<LyraChartPoint> Supplies = Series(month => 2_400 + (month * 5 % 12 * 130));

    private static readonly IReadOnlyList<LyraChartPoint> Energy = Series(month => 7_200 + (Math.Abs(6 - (month % 12)) * 640));

    private static readonly IReadOnlyList<LyraChartPoint> Maintenance = Series(month => 4_500 + (month * 7 % 5 * 900));

    // The last year at first; the end follows the last month until a handle moves it.
    private int? RangeStart { get; set; } = 12;

    private int? RangeEnd { get; set; }

    private static string Money(double value) => value.ToString("N0", CultureInfo.CurrentCulture) + " €";

    private static IReadOnlyList<LyraChartPoint> Series(Func<int, double> amount) =>
        [.. Enumerable.Range(0, 24).Select(month => new LyraChartPoint(month, amount(month)))];
}

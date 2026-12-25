namespace LyraEuropa.Blazor.Components;

/// <summary>What the tooltip card of one category says: its rows, its totals and the shares of its ring.</summary>
internal sealed class ChartTooltipCardModel
{
    private ChartTooltipCardModel(IReadOnlyList<Row> rows, IReadOnlyList<Row> totals)
    {
        Rows = rows;
        Totals = totals;
    }

    /// <summary>One line of the card: the colour mark (null for none), the name, the value and the share of the whole.</summary>
    /// <param name="ColorSlot">The slot of the colour of its series in the palette.</param>
    /// <param name="Name">The name of the series.</param>
    /// <param name="Value">The value.</param>
    /// <param name="Share">The share of the sum of the parts, from 0 to 1; null when shares say nothing.</param>
    internal sealed record Row(int? ColorSlot, string Name, double Value, double? Share);

    /// <summary>One series at the category: its name, its colour, its value and whether it is the total of the others.</summary>
    internal sealed record Entry(string Name, int ColorSlot, double Value, bool IsTotal);

    /// <summary>The series, in the order they registered, the totals aside.</summary>
    internal IReadOnlyList<Row> Rows { get; }

    /// <summary>
    /// The total rows: every series that is one, in the order they registered (this year and last year, say), else the
    /// sum of two or more series; empty for none.
    /// </summary>
    internal IReadOnlyList<Row> Totals { get; }

    /// <summary>The rows the ring draws: those with a positive share, when there are two at least; else none.</summary>
    internal IReadOnlyList<Row> Ring
    {
        get
        {
            var parts = Rows.Where(row => row.Share > 0).ToArray();
            return parts.Length >= 2 ? parts : [];
        }
    }

    /// <summary>
    /// The card of the <paramref name="entries"/> of a category. With <paramref name="showTotal"/>, shares are given
    /// when there are two parts or more, none of them negative and their sum above zero; the totals are the entries that
    /// declare themselves one, else the sum of the parts, named <paramref name="totalName"/>. Without it, every entry is a
    /// plain row.
    /// </summary>
    internal static ChartTooltipCardModel Create(IReadOnlyList<Entry> entries, bool showTotal, string totalName)
    {
        if (!showTotal)
        {
            return new([.. entries.Select(entry => new Row(entry.ColorSlot, entry.Name, entry.Value, null))], []);
        }

        var totals = entries.Where(entry => entry.IsTotal).Select(entry => new Row(entry.ColorSlot, entry.Name, entry.Value, null)).ToArray();
        var parts = entries.Where(entry => !entry.IsTotal).ToArray();
        var sum = parts.Sum(part => part.Value);
        var shared = parts.Length >= 2 && sum > 0 && Array.TrueForAll(parts, part => part.Value >= 0);
        var rows = parts.Select(part => new Row(part.ColorSlot, part.Name, part.Value, shared ? part.Value / sum : null)).ToArray();
        return new(rows, totals.Length == 0 && parts.Length >= 2 ? [new Row(null, totalName, sum, null)] : totals);
    }
}

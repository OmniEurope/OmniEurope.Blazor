using LyraEuropa.Blazor.Components;
using LyraEuropa.Blazor.Components.Journal;

namespace LyraEuropa.Blazor.Showcase.Examples.Data;

/// <summary>The filters and the sorts of the demonstration journal, on lines held in memory.</summary>
internal static class DemonstrationJournalFilter
{
    /// <summary>Whether <paramref name="line"/> passes every filter of <paramref name="query"/>.</summary>
    public static bool Keeps(LyraJournalQuery query, LyraJournalEntry line) =>
        (query.File is null || line.File == query.File)
        && (query.Level is null || line.Level == query.Level)
        && (query.From is null || line.Timestamp >= query.From)
        && (query.To is null || line.Timestamp <= query.To)
        && (query.Text is null || new[] { line.Message, line.CorrelationId }.Any(field => field?.Contains(query.Text, StringComparison.OrdinalIgnoreCase) == true))
        && query.Filters.All(filter => Keeps(filter, line));

    /// <summary>The lines in the order of <paramref name="query"/>, the newest first among equals.</summary>
    public static IEnumerable<LyraJournalEntry> Sort(LyraJournalQuery query, IEnumerable<LyraJournalEntry> lines)
    {
        Func<LyraJournalEntry, IComparable> key = query.SortBy switch
        {
            LyraJournalField.Level => line => line.Level,
            LyraJournalField.Category => line => line.Category!,
            _ => line => line.Sequence
        };
        return (query.Descending ? lines.OrderByDescending(key) : lines.OrderBy(key)).ThenByDescending(line => line.Sequence);
    }

    private static bool Keeps(LyraJournalFilter filter, LyraJournalEntry line)
    {
        var value = filter.Field switch
        {
            LyraJournalField.Level => line.Level.ToString(),
            LyraJournalField.Category => line.Category!,
            _ => line.Message
        };
        var first = Compares(filter.Operator, value, filter.Value);
        return filter.SecondOperator is not { } second
            ? first
            : filter.Logic == LyraDataGridLogicalOperator.Or
                ? first || Compares(second, value, filter.SecondValue)
                : first && Compares(second, value, filter.SecondValue);
    }

    private static bool Compares(LyraDataGridFilterOperator comparison, string value, string? wanted) => comparison switch
    {
        LyraDataGridFilterOperator.Contains => value.Contains(wanted!, StringComparison.OrdinalIgnoreCase),
        LyraDataGridFilterOperator.DoesNotContain => !value.Contains(wanted!, StringComparison.OrdinalIgnoreCase),
        LyraDataGridFilterOperator.Equals => value.Equals(wanted, StringComparison.OrdinalIgnoreCase),
        LyraDataGridFilterOperator.NotEquals => !value.Equals(wanted, StringComparison.OrdinalIgnoreCase),
        LyraDataGridFilterOperator.StartsWith => value.StartsWith(wanted!, StringComparison.OrdinalIgnoreCase),
        LyraDataGridFilterOperator.EndsWith => value.EndsWith(wanted!, StringComparison.OrdinalIgnoreCase),
        LyraDataGridFilterOperator.In => LyraDataGridFilterValues.Split(wanted).Contains(value),
        LyraDataGridFilterOperator.NotIn => !LyraDataGridFilterValues.Split(wanted).Contains(value),
        LyraDataGridFilterOperator.IsNull or LyraDataGridFilterOperator.IsEmpty => value.Length == 0,
        LyraDataGridFilterOperator.IsNotNull or LyraDataGridFilterOperator.IsNotEmpty => value.Length > 0,
        // No column of this journal is compared by order: its dates are chosen above the lines.
        _ => throw new LyraJournalException(LyraJournalError.Unsupported)
    };
}

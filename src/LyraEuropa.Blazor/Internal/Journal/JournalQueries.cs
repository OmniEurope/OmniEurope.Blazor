namespace LyraEuropa.Blazor.Components.Journal;

/// <summary>Turns the sorts and filters of the grid, told in the reader's time zone, into those of a journal source, told in UTC.</summary>
internal static class JournalQueries
{
    private const string BoundFormat = "yyyy-MM-dd'T'HH:mm:ss";

    /// <summary>Completes <paramref name="query"/> with the block, the sort and the filters of <paramref name="request"/>.</summary>
    internal static LyraJournalQuery With(LyraJournalQuery query, LyraDataGridLoadRequest request, TimeZoneInfo zone) => query with
    {
        Page = request.Page,
        PageSize = request.PageSize,
        // Without a sort, the order of the page: the newest line first.
        SortBy = request.SortKey is { } key ? Enum.Parse<LyraJournalField>(key) : LyraJournalField.Timestamp,
        Descending = request.SortKey is null || request.SortDescending,
        Filters = [.. request.Filters.Select(filter => Filter(filter, zone))]
    };

    /// <summary>A date and time read on the reader's clock, as an instant. A time the change to summer time skips is moved past it.</summary>
    internal static DateTimeOffset Instant(DateTime local, TimeZoneInfo zone)
    {
        var time = DateTime.SpecifyKind(local, DateTimeKind.Unspecified);
        if (zone.IsInvalidTime(time))
        {
            time = time.AddHours(1);
        }

        return new DateTimeOffset(time, zone.GetUtcOffset(time)).ToUniversalTime();
    }

    private static LyraJournalFilter Filter(LyraDataGridFilter filter, TimeZoneInfo zone)
    {
        var field = Enum.Parse<LyraJournalField>(filter.Key);
        return new LyraJournalFilter(
            field,
            filter.Operator,
            Value(field, filter.Value, zone),
            filter.LogicalOperator,
            filter.SecondOperator,
            Value(field, filter.SecondValue, zone));
    }

    private static string? Value(LyraJournalField field, string? value, TimeZoneInfo zone) =>
        field == LyraJournalField.Timestamp && value is not null
            ? Instant(DateTime.ParseExact(value, BoundFormat, CultureInfo.InvariantCulture), zone).ToString(BoundFormat, CultureInfo.InvariantCulture) + "Z"
            : value;
}

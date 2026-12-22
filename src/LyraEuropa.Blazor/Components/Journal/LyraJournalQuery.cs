namespace LyraEuropa.Blazor.Components.Journal;

/// <summary>A block of lines asked of a journal source. The conditions add up.</summary>
public sealed record LyraJournalQuery
{
    /// <summary>False for the journal, true for the lines the exclusion rules filtered out.</summary>
    public bool Excluded { get; init; }

    /// <summary>The only file to read; null for all of them.</summary>
    public string? File { get; init; }

    /// <summary>The only level wanted; null for all of them.</summary>
    public LyraLogLevel? Level { get; init; }

    /// <summary>The start of the period, included; null for no start.</summary>
    public DateTimeOffset? From { get; init; }

    /// <summary>
    /// The end of the period, included; null for no end. The page also uses it to hold the lines still
    /// while the reader looks further down: it then sends the <see cref="LyraJournalAnswer.ReadAt"/> of the
    /// first block.
    /// </summary>
    public DateTimeOffset? To { get; init; }

    /// <summary>The text searched for; null for none. The source decides where it looks: in the message at least.</summary>
    public string? Text { get; init; }

    /// <summary>The filters of the columns.</summary>
    public IReadOnlyList<LyraJournalFilter> Filters { get; init; } = [];

    /// <summary>The column the lines are sorted by.</summary>
    public LyraJournalField SortBy { get; init; } = LyraJournalField.Timestamp;

    /// <summary>Whether the sort goes down: the newest line first, by default.</summary>
    public bool Descending { get; init; } = true;

    /// <summary>The block wanted, from 1.</summary>
    public int Page { get; init; } = 1;

    /// <summary>The lines of a block.</summary>
    public int PageSize { get; init; } = 50;
}

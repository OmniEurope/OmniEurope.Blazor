namespace LyraEuropa.Blazor.Components.Journal;

/// <summary>A block of lines, and what is known of the whole the query describes.</summary>
public sealed record LyraJournalAnswer
{
    /// <summary>The lines of the block.</summary>
    public required IReadOnlyList<LyraJournalEntry> Entries { get; init; }

    /// <summary>How many lines the query finds in all.</summary>
    public required int TotalCount { get; init; }

    /// <summary>When the source read its files. Sent back as <see cref="LyraJournalQuery.To"/>, it leaves out the lines written since.</summary>
    public required DateTimeOffset ReadAt { get; init; }

    /// <summary>The lines of the journal under the same filters; null when unknown.</summary>
    public int? JournalCount { get; init; }

    /// <summary>The lines filtered out under the same filters; null when unknown.</summary>
    public int? ExcludedCount { get; init; }

    /// <summary>How many log files exist; null when unknown. A change makes the page read the list again.</summary>
    public int? FileCount { get; init; }

    /// <summary>Whether the source stopped before the end of the files, so that lines are missing. The page says so.</summary>
    public bool Truncated { get; init; }

    /// <summary>Whether the rules could not be read, so that nothing is filtered out. The page says so.</summary>
    public bool RulesFailed { get; init; }

    /// <summary>The files that could not be read in full. The page names them.</summary>
    public IReadOnlyList<LyraJournalIssue> Issues { get; init; } = [];

    /// <summary>The mark of <see cref="ILyraJournalSource.GetVersionAsync"/> when these lines were read; null when the source has none.</summary>
    public string? Version { get; init; }
}

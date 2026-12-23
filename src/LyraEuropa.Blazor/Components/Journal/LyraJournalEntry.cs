namespace LyraEuropa.Blazor.Components.Journal;

/// <summary>
/// A line of the journal. <see cref="File"/> and <see cref="Sequence"/> identify it for as long as the file
/// exists; its position in an answer never does, since every new line moves it.
/// </summary>
public sealed record LyraJournalEntry
{
    /// <summary>The file that holds the line.</summary>
    public required string File { get; init; }

    /// <summary>The rank of the line in its file, which never changes.</summary>
    public required long Sequence { get; init; }

    /// <summary>When the line was written.</summary>
    public required DateTimeOffset Timestamp { get; init; }

    /// <summary>The severity.</summary>
    public required LyraLogLevel Level { get; init; }

    /// <summary>The text of the line.</summary>
    public required string Message { get; init; }

    /// <summary>The message before its values were put in; null when unknown.</summary>
    public string? Template { get; init; }

    /// <summary>What wrote the line; null when unknown.</summary>
    public string? Category { get; init; }

    /// <summary>The exception, stack included; null when the line has none.</summary>
    public string? Exception { get; init; }

    /// <summary>The identifier shared by the lines of one operation; null when there is none.</summary>
    public string? CorrelationId { get; init; }

    /// <summary>The request served when the line was written; null when there is none.</summary>
    public string? Request { get; init; }

    /// <summary>The line number in the file; null when unknown.</summary>
    public long? Line { get; init; }

    /// <summary>The other values of the line.</summary>
    public IReadOnlyList<LyraJournalProperty> Properties { get; init; } = [];

    /// <summary>The text of the rule that filtered the line out; null for a line of the journal.</summary>
    public string? ExcludedBy { get; init; }
}

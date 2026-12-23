namespace LyraEuropa.Blazor.Components.Journal;

/// <summary>A column of the journal the source can sort or filter.</summary>
public enum LyraJournalField
{
    /// <summary>When the line was written.</summary>
    Timestamp,

    /// <summary>The severity.</summary>
    Level,

    /// <summary>What wrote the line.</summary>
    Category,

    /// <summary>The text of the line.</summary>
    Message,

    /// <summary>The identifier shared by the lines of one operation.</summary>
    CorrelationId
}

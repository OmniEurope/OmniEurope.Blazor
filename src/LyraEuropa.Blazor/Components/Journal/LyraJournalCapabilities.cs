namespace LyraEuropa.Blazor.Components.Journal;

/// <summary>
/// What a journal source can do. Everything is off or empty by default: the page shows only what is declared.
/// </summary>
public sealed record LyraJournalCapabilities
{
    /// <summary>Whether exclusion rules exist: the tab of the filtered lines and the rules dialog.</summary>
    public bool Rules { get; init; }

    /// <summary>Whether a rule can be changed in place. Without it a rule is deleted and added again.</summary>
    public bool RuleEditing { get; init; }

    /// <summary>How the category of a new rule is compared: it contains the text typed, by default.</summary>
    public LyraJournalRuleMatch NewRuleMatch { get; init; } = LyraJournalRuleMatch.Contains;

    /// <summary>Whether a chosen log file can be downloaded.</summary>
    public bool Download { get; init; }

    /// <summary>Whether every line the filters keep can be exported as a file (<see cref="ILyraJournalSource.ExportAsync"/>).</summary>
    public bool Export { get; init; }

    /// <summary>Whether old log files can be deleted from the page.</summary>
    public bool Purge { get; init; }

    /// <summary>The columns the source sorts; the others have no sort.</summary>
    public IReadOnlyList<LyraJournalField> SortFields { get; init; } = [];

    /// <summary>The columns the source filters; the others have no filter.</summary>
    public IReadOnlyList<LyraJournalField> FilterFields { get; init; } = [];

    /// <summary>The longest text the search accepts, 200 characters by default.</summary>
    public int MaxTextLength { get; init; } = 200;

    /// <summary>The longest text a rule looks for in a message, 1000 characters by default.</summary>
    public int MaxRulePatternLength { get; init; } = 1000;

    /// <summary>The longest category of a rule, 1000 characters by default.</summary>
    public int MaxRuleCategoryLength { get; init; } = 1000;

    /// <summary>The days of retention the source is configured with, proposed for a purge; null when it has none.</summary>
    public int? RetentionDays { get; init; }

    /// <summary>How often the page asks for new lines when the source has no change signal, 5 seconds by default.</summary>
    public TimeSpan FollowInterval { get; init; } = TimeSpan.FromSeconds(5);
}

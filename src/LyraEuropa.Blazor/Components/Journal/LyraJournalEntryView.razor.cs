namespace LyraEuropa.Blazor.Components.Journal;

/// <summary>
/// A line of the journal in full: its facts, its message, its exception and its other values, with two copies,
/// as text and as Markdown. <see cref="LyraSystemJournalPage"/> opens it in a dialog.
/// </summary>
public partial class LyraJournalEntryView
{
    /// <summary>The line shown.</summary>
    [Parameter, EditorRequired]
    public LyraJournalEntry Entry { get; set; } = default!;

    /// <summary>The time zone the times are told in. Null, the default, is the one of the machine that runs the component.</summary>
    [Parameter]
    public TimeZoneInfo? TimeZone { get; set; }

    private string Time => JournalWords.Time(Entry.Timestamp, TimeZone ?? TimeZoneInfo.Local);

    private string LevelText => Localize(JournalWords.LevelKey(Entry.Level));

    // The facts the line really has, by the key of their name: a missing one takes no place.
    private IEnumerable<(string Term, string Value)> Facts => new (string Term, string? Value)[]
        {
            ("JournalCategory", Entry.Category),
            ("JournalCorrelationId", Entry.CorrelationId),
            ("JournalRequest", Entry.Request),
            ("JournalFile", Entry.Line is { } line ? $"{Entry.File}:{line.ToString(CultureInfo.InvariantCulture)}" : Entry.File),
            ("JournalTemplate", Entry.Template == Entry.Message ? null : Entry.Template),
            ("JournalExcludedBy", Entry.ExcludedBy)
        }
        .Where(fact => fact.Value is not null)
        .Select(fact => (fact.Term, fact.Value!));
}

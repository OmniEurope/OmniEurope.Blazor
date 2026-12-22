using LyraEuropa.Blazor.Components;
using LyraEuropa.Blazor.Components.Journal;
using Microsoft.AspNetCore.Components;

namespace LyraEuropa.Blazor.Showcase.Examples.Data;

/// <summary>The rules and the detail of a line of the journal, over a demonstration source of their own.</summary>
public partial class JournalPartsExample
{
    private readonly LyraJournalCapabilities _offers = new() { Rules = true, RuleEditing = true };
    private DemonstrationJournal _journal = default!;
    private LyraJournalEntry? _failed;

    /// <inheritdoc />
    protected override async Task OnInitializedAsync()
    {
        _journal = new DemonstrationJournal(TimeProvider.System, complete: true);
        _failed = (await _journal.ReadAsync(new LyraJournalQuery { Level = LyraLogLevel.Error, PageSize = 1 }, CancellationToken.None)).Entries[0];
    }
}

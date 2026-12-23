using LyraEuropa.Blazor.Components.Journal;
using Microsoft.AspNetCore.Components;

namespace LyraEuropa.Blazor.Showcase.Examples.Data;

/// <summary>The system journal page over a demonstration source, whose offers, arrivals and failures are parameters.</summary>
public partial class SystemJournalExample
{
    private DemonstrationJournal? _journal;

    /// <summary>Whether the source offers the rules, the download, the export and the purge, or only the lines.</summary>
    [Parameter]
    public bool Complete { get; set; } = true;

    /// <summary>Whether a new line is written every three seconds.</summary>
    [Parameter]
    public bool Arrivals { get; set; } = true;

    /// <summary>Whether the source takes two seconds to answer.</summary>
    [Parameter]
    public bool Slow { get; set; }

    /// <summary>The text the page starts by searching for, as a link of the application would give it.</summary>
    [Parameter]
    public string? Search { get; set; }

    /// <summary>Whether the source stops answering.</summary>
    [Parameter]
    public bool Failing { get; set; }

    private DemonstrationJournal Journal => _journal!;

    /// <inheritdoc />
    protected override void OnParametersSet()
    {
        // What a source offers is asked once: another offer is another source.
        if (_journal?.Complete != Complete)
        {
            _journal = new DemonstrationJournal(TimeProvider.System, Complete);
        }

        _journal.Arrivals = Arrivals;
        _journal.Slow = Slow;
        _journal.Failing = Failing;
    }
}

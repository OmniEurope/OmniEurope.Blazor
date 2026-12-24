using Microsoft.AspNetCore.Components;

namespace LyraEuropa.Blazor.Components.Journal;

/// <summary>What the dialog of the exclusion rules reads of the journal page that opened it, and tells it.</summary>
internal interface IJournalRulesHost
{
    /// <summary>Raised when what the dialog shows of the page changed: its source, what that one can do, the content of the host.</summary>
    event Action? RulesChanged;

    /// <summary>What the application adds above the rules.</summary>
    RenderFragment? RulesContent { get; }

    /// <summary>What the source on screen can do; null until it answered.</summary>
    LyraJournalCapabilities? Capabilities { get; }

    /// <summary>The source on screen.</summary>
    ILyraJournalSource Source { get; }

    /// <summary>The rules of <paramref name="source"/> changed: the page reads its lines again while it still shows that source.</summary>
    Task RereadAsync(ILyraJournalSource source);
}

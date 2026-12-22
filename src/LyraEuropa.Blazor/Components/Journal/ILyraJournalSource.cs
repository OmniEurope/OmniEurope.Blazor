namespace LyraEuropa.Blazor.Components.Journal;

/// <summary>
/// Where <see cref="LyraSystemJournalPage"/> reads its lines and sends its actions. The host writes the
/// link to its own log service; the page knows nothing else. Three members are enough for a journal that is
/// only read. The others belong to a capability of <see cref="LyraJournalCapabilities"/>: a source that does
/// not declare one is never asked for it, and the page does not show it.
/// </summary>
/// <remarks>
/// A refusal or a failure is a <see cref="LyraJournalException"/>, whose <see cref="LyraJournalError"/> the
/// page puts into words; any other exception is shown as an unavailable service. Once a cancellation was asked,
/// whatever the source answers or throws is dropped. The source also decides whose lines these are (an
/// organization, a tenant): the page passes no such scope, and protects nothing. The page does not wait for one
/// answer before it asks for something else: a source bears calls that overlap.
/// </remarks>
public interface ILyraJournalSource
{
    /// <summary>What the source can do. Read once, before anything else.</summary>
    /// <param name="cancellationToken">Cancelled when the page is left or given another source.</param>
    /// <returns>The capabilities, which decide what the page shows.</returns>
    Task<LyraJournalCapabilities> GetCapabilitiesAsync(CancellationToken cancellationToken);

    /// <summary>The log files the reader can choose from, in the order they are listed.</summary>
    /// <param name="cancellationToken">Cancelled when the page is left or given another source.</param>
    /// <returns>The files.</returns>
    Task<IReadOnlyList<LyraJournalFile>> GetFilesAsync(CancellationToken cancellationToken);

    /// <summary>One block of lines, sorted and filtered over the whole journal.</summary>
    /// <param name="query">What is asked: the tab, the filters, the sort and the block.</param>
    /// <param name="cancellationToken">Cancelled when the reader moved on or left.</param>
    /// <returns>The lines of the block and what is known of the whole.</returns>
    Task<LyraJournalAnswer> ReadAsync(LyraJournalQuery query, CancellationToken cancellationToken);

    /// <summary>
    /// A cheap mark that changes whenever the journal does, compared with
    /// <see cref="LyraJournalAnswer.Version"/> to avoid reading again for nothing. Null, the default, when the
    /// source has none: the page then reads the lines again at every turn.
    /// </summary>
    /// <param name="cancellationToken">Cancelled when the page is left or given another source.</param>
    /// <returns>The mark, or null.</returns>
    Task<string?> GetVersionAsync(CancellationToken cancellationToken) => Task.FromResult<string?>(null);

    /// <summary>
    /// Subscribes to the changes of the journal (a push from the server). Null, the default, when the source
    /// has no such signal: the page then asks every <see cref="LyraJournalCapabilities.FollowInterval"/>.
    /// </summary>
    /// <param name="changed">
    /// Called, from any thread, when the journal may have changed, and once after a lost connection is back: the page
    /// no longer asks by itself, and nothing else would tell it what it missed meanwhile.
    /// </param>
    /// <param name="cancellationToken">Cancelled when the page is left or given another source.</param>
    /// <returns>The subscription, disposed when the page is left or given another source, or null.</returns>
    Task<IAsyncDisposable?> WatchAsync(Action changed, CancellationToken cancellationToken) => Task.FromResult<IAsyncDisposable?>(null);

    /// <summary>The exclusion rules (<see cref="LyraJournalCapabilities.Rules"/>).</summary>
    /// <param name="preview">A rule not saved yet whose matching lines are counted; null for none.</param>
    /// <param name="cancellationToken">Cancelled when the rules are closed. An answer about a text typed over is dropped, not cancelled.</param>
    /// <returns>The rules, and the count of the preview.</returns>
    Task<LyraJournalRuleList> GetRulesAsync(LyraJournalRuleDraft? preview, CancellationToken cancellationToken) =>
        throw new LyraJournalException(LyraJournalError.Unsupported);

    /// <summary>Adds a rule (<see cref="LyraJournalCapabilities.Rules"/>).</summary>
    /// <param name="rule">The rule to add.</param>
    /// <param name="cancellationToken">Never cancelled by the page: a change goes to its end and its outcome is told, even once the rules are closed.</param>
    /// <returns>A task that completes once the rule applies.</returns>
    Task AddRuleAsync(LyraJournalRuleDraft rule, CancellationToken cancellationToken) =>
        throw new LyraJournalException(LyraJournalError.Unsupported);

    /// <summary>Replaces a rule (<see cref="LyraJournalCapabilities.RuleEditing"/>).</summary>
    /// <param name="id">The rule to replace.</param>
    /// <param name="rule">What it becomes.</param>
    /// <param name="cancellationToken">Never cancelled by the page: a change goes to its end and its outcome is told, even once the rules are closed.</param>
    /// <returns>A task that completes once the rule applies.</returns>
    Task UpdateRuleAsync(string id, LyraJournalRuleDraft rule, CancellationToken cancellationToken) =>
        throw new LyraJournalException(LyraJournalError.Unsupported);

    /// <summary>Switches a rule on or off (<see cref="LyraJournalCapabilities.Rules"/>).</summary>
    /// <param name="id">The rule.</param>
    /// <param name="enabled">Whether it filters lines out from now on.</param>
    /// <param name="cancellationToken">Never cancelled by the page: a change goes to its end and its outcome is told, even once the rules are closed.</param>
    /// <returns>A task that completes once the change applies.</returns>
    Task SetRuleEnabledAsync(string id, bool enabled, CancellationToken cancellationToken) =>
        throw new LyraJournalException(LyraJournalError.Unsupported);

    /// <summary>Deletes a rule (<see cref="LyraJournalCapabilities.Rules"/>); its lines return to the journal.</summary>
    /// <param name="id">The rule.</param>
    /// <param name="cancellationToken">Never cancelled by the page: a change goes to its end and its outcome is told, even once the rules are closed.</param>
    /// <returns>A task that completes once the rule is gone.</returns>
    Task DeleteRuleAsync(string id, CancellationToken cancellationToken) =>
        throw new LyraJournalException(LyraJournalError.Unsupported);

    /// <summary>What a purge would delete, without deleting anything (<see cref="LyraJournalCapabilities.Purge"/>).</summary>
    /// <param name="days">The age, in days, past which a file is deleted.</param>
    /// <param name="cancellationToken">Cancelled when the page is left. An answer about days changed since is dropped, not cancelled.</param>
    /// <returns>The files concerned.</returns>
    Task<LyraJournalPurgePlan> PreviewPurgeAsync(int days, CancellationToken cancellationToken) =>
        throw new LyraJournalException(LyraJournalError.Unsupported);

    /// <summary>Deletes for good the log files older than <paramref name="days"/> (<see cref="LyraJournalCapabilities.Purge"/>).</summary>
    /// <param name="days">The age, in days, past which a file is deleted.</param>
    /// <param name="cancellationToken">Never cancelled by the page: once confirmed, a purge goes to its end and its outcome is told, even once the page is left.</param>
    /// <returns>What was really deleted.</returns>
    Task<LyraJournalPurgeResult> PurgeAsync(int days, CancellationToken cancellationToken) =>
        throw new LyraJournalException(LyraJournalError.Unsupported);

    /// <summary>The content of a log file (<see cref="LyraJournalCapabilities.Download"/>).</summary>
    /// <param name="file">The name of a file of <see cref="GetFilesAsync"/>.</param>
    /// <param name="cancellationToken">Cancelled when the page is left.</param>
    /// <returns>The readable content; the page disposes it.</returns>
    Task<Stream> OpenFileAsync(string file, CancellationToken cancellationToken) =>
        throw new LyraJournalException(LyraJournalError.Unsupported);

    /// <summary>Every line the filters keep, as a file (<see cref="LyraJournalCapabilities.Export"/>).</summary>
    /// <param name="query">
    /// The tab, the filters and the sort on screen. Its <see cref="LyraJournalQuery.Page"/> and
    /// <see cref="LyraJournalQuery.PageSize"/> say nothing here: the export holds the whole answer, not a block.
    /// </param>
    /// <param name="cancellationToken">Cancelled when the page is left.</param>
    /// <returns>The file to hand to the reader.</returns>
    Task<LyraJournalExport> ExportAsync(LyraJournalQuery query, CancellationToken cancellationToken) =>
        throw new LyraJournalException(LyraJournalError.Unsupported);
}

namespace LyraEuropa.Blazor.Components;

/// <summary>How <see cref="LyraPreferences"/> keeps the browser cache in step with the host's <see cref="ILyraPreferenceStore"/>.</summary>
public sealed class LyraPreferencesOptions
{
    /// <summary>
    /// The interval of the periodic synchronization; one minute by default. <see cref="Timeout.InfiniteTimeSpan"/>
    /// turns the periodic synchronization off: the cache then follows the store when a tab becomes
    /// visible again (limited by <see cref="MinSyncGap"/>), when a preference is first read (never limited:
    /// a page load re-reads each cached key it reads once) and on <see cref="LyraPreferences.SyncAsync"/>. A host that learns of a change by its own signal (a SignalR
    /// hub, for instance) can turn the periodic synchronization off and call
    /// <see cref="LyraPreferences.SyncAsync"/> when the signal arrives. Any other value must be positive.
    /// </summary>
    public TimeSpan SyncInterval { get; set; } = TimeSpan.FromMinutes(1);

    /// <summary>
    /// The shortest time between two tab-visible synchronizations: a tab becoming visible again does not
    /// synchronize when the cache was synchronized less than this ago (the date is kept in the browser cache,
    /// so it holds across page loads and tabs of the same browser and user). Thirty seconds by default. The
    /// first read of a preference is not limited: a page load still re-reads each cached key it reads once, so
    /// a reload shows the store's value. The periodic synchronization (<see cref="SyncInterval"/>) and
    /// <see cref="LyraPreferences.SyncAsync"/> are never limited.
    /// <see cref="TimeSpan.Zero"/> removes the limit; any other value must be positive.
    /// </summary>
    public TimeSpan MinSyncGap { get; set; } = TimeSpan.FromSeconds(30);

    /// <summary>
    /// What the preferences are while the store names no signed-in user (<see cref="LyraPreferences.NoUserScope"/>):
    /// <see cref="LyraSignedOutPreferences.Defaults"/> by default (defaults, nothing kept), or
    /// <see cref="LyraSignedOutPreferences.Browser"/> to keep the visitor's preferences in the browser, merged into
    /// the account at sign-in. Without a store there is no signed-out state, and this has no effect.
    /// </summary>
    public LyraSignedOutPreferences SignedOut { get; set; } = LyraSignedOutPreferences.Defaults;

    /// <summary>
    /// Keeps the state of every <see cref="LyraDataGrid{TItem}"/> (filters, sorts, page size, groups, column
    /// widths, order, visibility and frozen columns), even one without a <c>StateKey</c>: such a grid is
    /// keyed by the current route, its integer and GUID segments replaced by <c>*</c>, then its <c>Id</c>,
    /// else a signature of its declared column keys. False by default: only the grids with a <c>StateKey</c>
    /// (or <c>PersistState</c> true) keep their state. A grid opts out with <c>PersistState</c> false.
    /// Set it through <c>services.Configure&lt;LyraPreferencesOptions&gt;</c> or the configuration of
    /// <c>AddLyraEuropaPreferences</c>.
    /// </summary>
    public bool PersistGridState { get; set; }
}

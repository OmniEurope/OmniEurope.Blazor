using Microsoft.Extensions.Logging;

namespace LyraEuropa.Blazor.Components;

/// <summary>
/// The reconciliation of the browser cache of <see cref="LyraPreferences"/> with the host's store: the
/// synchronization (what the store changed, what the cache holds unconfirmed), the arbitration of a store
/// value against a cached one by date, the confirmed write, and the check that the store still answers for
/// the user the cache belongs to. Each read-decide-write of a cached entry runs under <c>cacheGate</c>,
/// shared with the writes of <see cref="LyraPreferences"/>, so a write made meanwhile is never lost.
/// </summary>
internal sealed class PreferenceSynchronizer(ILyraPreferenceStore store, PreferenceStoreAccess access, SemaphoreSlim cacheGate, TimeProvider time, ILogger logger)
{
    /// <summary>
    /// One synchronization; the changes it applied are added to <paramref name="changes"/>, for the caller
    /// to raise once the synchronization gate is free (even when this one fails half-way). False, with
    /// nothing written to the cache or to the store, when the store now answers for another user than the
    /// cache belongs to.
    /// </summary>
    internal async Task<bool> SyncAsync(PreferenceCache cache, List<LyraPreferenceChangedEventArgs> changes, CancellationToken cancellationToken)
    {
        var since = await cache.ReadLastSyncAsync(cancellationToken);
        var (stored, watermark) = Latest(await access.CallAsync(current => current.GetChangedSinceAsync(since, cancellationToken), cancellationToken));
        // Checked once the store has answered, before anything is written to it or to the cache: its answer
        // is of the user it was given for, which must be the one the cache belongs to.
        if (await UserChangedAsync(cache, wait: true, cancellationToken) != false)
        {
            return false;
        }

        var entries = await cache.EntriesAsync(cancellationToken);
        await PushDirtyAsync(cache, entries, stored, changes, cancellationToken);
        foreach (var (key, preference) in stored)
        {
            // The snapshot taken above may be stale by now: the entry is read again before deciding.
            if (await ApplyStoredAsync(cache, key, preference, cancellationToken) is { } change)
            {
                changes.Add(change);
            }
        }

        // The mark is a date of the store's own preferences, never this device's clock, so a change
        // dated by another device is not skipped because the two clocks differ: the store's receipt date when
        // it sets one, so a value received later but dated earlier (another device) is still read next time.
        if (watermark is { } next && (since is not { } previous || next > previous))
        {
            await cache.WriteLastSyncAsync(next, cancellationToken);
        }

        // Only a synchronization that went through counts: a failed one is tried again by the next trigger.
        await cache.WriteSyncedAtAsync(time.GetUtcNow(), cancellationToken);
        return true;
    }

    /// <summary>
    /// Whether the cache was synchronized less than <paramref name="gap"/> ago (this device's clock, kept in the
    /// browser cache so a new page load or another tab of the same user sees it); never when the gap is zero.
    /// </summary>
    internal async Task<bool> SyncedWithinAsync(PreferenceCache cache, TimeSpan gap, CancellationToken cancellationToken)
    {
        if (gap <= TimeSpan.Zero || await cache.ReadSyncedAtAsync(cancellationToken) is not { } synced)
        {
            return false;
        }

        var elapsed = time.GetUtcNow() - synced;
        // A clock set back is not "recent": the next trigger synchronizes and the date is written again.
        return elapsed >= TimeSpan.Zero && elapsed < gap;
    }

    /// <summary>
    /// The latest store value of each key listed (by <see cref="LyraPreference.UpdatedAt"/>, the arbitration date),
    /// and the cursor of the next read: the latest <see cref="LyraPreference.ReceivedAt"/> of the list, or
    /// <see cref="LyraPreference.UpdatedAt"/> for a preference the store did not stamp.
    /// </summary>
    private static (Dictionary<string, LyraPreference> Stored, DateTimeOffset? Watermark) Latest(IReadOnlyList<LyraPreference> changes)
    {
        var stored = new Dictionary<string, LyraPreference>(StringComparer.Ordinal);
        DateTimeOffset? watermark = null;
        foreach (var preference in changes)
        {
            if (string.IsNullOrWhiteSpace(preference?.Key))
            {
                continue;
            }

            if (!stored.TryGetValue(preference.Key, out var known) || preference.UpdatedAt > known.UpdatedAt)
            {
                stored[preference.Key] = preference;
            }

            var received = preference.ReceivedAt ?? preference.UpdatedAt;
            watermark = watermark is { } mark && mark >= received ? mark : received;
        }

        return (stored, watermark);
    }

    /// <summary>
    /// Writes each unconfirmed entry to the store, unless the store holds a value at least as late,
    /// which is then left in <paramref name="stored"/> to replace it. A write the store answers with
    /// another value adds that change to <paramref name="changes"/>.
    /// </summary>
    private async Task PushDirtyAsync(PreferenceCache cache, Dictionary<string, PreferenceCacheEntry> entries,
        Dictionary<string, LyraPreference> stored, List<LyraPreferenceChangedEventArgs> changes, CancellationToken cancellationToken)
    {
        foreach (var (key, entry) in entries.Where(pair => pair.Value.Dirty))
        {
            // The store's value of a key it did not report as changed may still be later than the
            // unconfirmed one (written on another device before the last synchronization).
            var latest = stored.GetValueOrDefault(key) ?? await access.TryGetAsync(key, cancellationToken);
            if (latest is not null && latest.UpdatedAt >= entry.UpdatedAt)
            {
                stored[key] = latest;
                continue;
            }

            stored.Remove(key);
            if (await PushAsync(cache, new LyraPreference(key, entry.Value, entry.UpdatedAt), cancellationToken) is { } change)
            {
                changes.Add(change);
            }
        }
    }


    /// <summary>
    /// Sends the entries left unconfirmed in the browser cache by an earlier page (a reload that interrupted a
    /// write), as a synchronization would: each one the store holds no later value for is written, the others
    /// give way to the store's value. Only those entries: a write this page makes meanwhile is sent by its own
    /// push. Nothing is sent when the store now answers for another user than the cache belongs to.
    /// </summary>
    internal async Task SendPendingAsync(PreferenceCache cache, Dictionary<string, PreferenceCacheEntry> pending,
        List<LyraPreferenceChangedEventArgs> changes, CancellationToken cancellationToken)
    {
        if (await UserChangedAsync(cache, wait: true, cancellationToken) != false)
        {
            return;
        }

        var stored = new Dictionary<string, LyraPreference>(StringComparer.Ordinal);
        await PushDirtyAsync(cache, pending, stored, changes, cancellationToken);
        foreach (var (key, preference) in stored)
        {
            if (await ApplyStoredAsync(cache, key, preference, cancellationToken) is { } change)
            {
                changes.Add(change);
            }
        }
    }

    /// <summary>
    /// Merges the signed-out visitor's unconfirmed preferences (<see cref="PreferenceCache.Mirror"/> of
    /// <paramref name="cache"/>, <see cref="Components.LyraSignedOutPreferences.Browser"/>) into the account the cache belongs to,
    /// key by key: the account's value wins when the store holds one; otherwise the visitor's value is saved to the
    /// account (a removal the account never held has nothing to remove). Either way the visitor's entry is then
    /// confirmed, so it is merged once, and never into a later account. A store that fails throws: nothing is
    /// confirmed for the key it failed on, and the next opening merges again.
    /// </summary>
    internal async Task MergeVisitorAsync(PreferenceCache cache, List<LyraPreferenceChangedEventArgs> changes, CancellationToken cancellationToken)
    {
        if (cache.Mirror is not { } visitor)
        {
            return;
        }

        foreach (var (key, local) in (await visitor.EntriesAsync(cancellationToken)).Where(pair => pair.Value.Dirty))
        {
            var stored = await access.CallAsync(current => current.GetAsync(key, cancellationToken), cancellationToken);
            if (stored is not null)
            {
                if (await ApplyStoredAsync(cache, key, stored, cancellationToken) is { } applied)
                {
                    changes.Add(applied);
                }
            }
            else if (local.Value is not null && await QueueVisitorValueAsync(cache, key, local, cancellationToken)
                && await PushAsync(cache, new LyraPreference(key, local.Value, local.UpdatedAt), cancellationToken) is { } kept)
            {
                changes.Add(kept);
            }

            await ConfirmVisitorAsync(visitor, key, local, cancellationToken);
        }
    }

    /// <summary>Caches the visitor's value as the account's unconfirmed one, unless the account's cache already holds a later or equal entry; whether it did.</summary>
    private async Task<bool> QueueVisitorValueAsync(PreferenceCache cache, string key, PreferenceCacheEntry local, CancellationToken cancellationToken)
    {
        await cacheGate.WaitAsync(cancellationToken);
        try
        {
            if (await cache.ReadAsync(key, cancellationToken) is { } current && current.UpdatedAt >= local.UpdatedAt)
            {
                return false;
            }

            await cache.WriteAsync(key, new(local.Value, local.UpdatedAt, Dirty: true), cancellationToken);
            return true;
        }
        finally
        {
            cacheGate.Release();
        }
    }

    /// <summary>Marks the visitor's entry merged, unless it changed since it was read (the mirror may have replaced it with the account's value, already confirmed).</summary>
    private static async Task ConfirmVisitorAsync(PreferenceCache visitor, string key, PreferenceCacheEntry merged, CancellationToken cancellationToken)
    {
        if (await visitor.ReadAsync(key, cancellationToken) is { Dirty: true } current && current == merged)
        {
            await visitor.WriteAsync(key, merged with { Dirty = false }, cancellationToken);
        }
    }

    /// <summary>A store value in place of the cached one when it wins; the change to raise, if any.</summary>
    internal async Task<LyraPreferenceChangedEventArgs?> ApplyStoredAsync(PreferenceCache cache, string key, LyraPreference stored, CancellationToken cancellationToken)
    {
        var (current, applied) = await ApplyIfStoreWinsAsync(cache, key, stored, cancellationToken);
        return applied && current?.Value != stored.Value && (current is not null || stored.Value is not null)
            ? new(key, stored.Value, LyraPreferenceChangeOrigin.Store)
            : null;
    }

    /// <summary>
    /// Writes the store value to the cache when it wins over the entry cached at this moment: nothing
    /// cached, a later date, or an unconfirmed entry the store holds a value at least as late as. A
    /// local write made while the store answered is later, and stays.
    /// </summary>
    internal async Task<(PreferenceCacheEntry? Current, bool Applied)> ApplyIfStoreWinsAsync(PreferenceCache cache, string key,
        LyraPreference stored, CancellationToken cancellationToken)
    {
        await cacheGate.WaitAsync(cancellationToken);
        try
        {
            var current = await cache.ReadAsync(key, cancellationToken);
            if ((current is not null && stored.UpdatedAt < current.UpdatedAt) || (current is { Dirty: false } && stored.UpdatedAt == current.UpdatedAt))
            {
                return (current, false);
            }

            await cache.WriteAsync(key, new(stored.Value, stored.UpdatedAt, Dirty: false), cancellationToken);
            return (current, true);
        }
        finally
        {
            cacheGate.Release();
        }
    }

    /// <summary>
    /// Writes a preference to the store while the cached entry is still the one to write, then replaces the
    /// cached entry with the store's answer, confirmed: the store is the authority for dates, so a date it
    /// corrected (a device clock in the future) is the one later synchronizations compare. Nothing is saved
    /// when the store now answers for another user than the cache belongs to: a value is never saved for a
    /// user other than the one it was written for.
    /// </summary>
    /// <returns>The change to raise when the store answered with another value (it kept a later one); else null.</returns>
    internal async Task<LyraPreferenceChangedEventArgs?> PushAsync(PreferenceCache? cache, LyraPreference preference, CancellationToken cancellationToken)
    {
        // Checked under the store gate: an entry another write replaced is not saved over (its own push saves
        // it). An entry gone from the cache (cleared, or a browser that keeps nothing) is still saved.
        var kept = cache?.Kept(preference.Key) ?? PreferenceKept.Nowhere;
        var acknowledged = await access.TrySaveAsync(preference, kept, () => IsStillToSaveAsync(cache, preference, cancellationToken), cancellationToken);
        if (acknowledged is null || cache is null)
        {
            return null;
        }

        // Confirmed: unless a later write replaced it meanwhile (its own push is acknowledged in turn), the
        // cached entry becomes the store's answer, no longer pending.
        await cacheGate.WaitAsync(cancellationToken);
        try
        {
            if (await cache.ReadAsync(preference.Key, cancellationToken) is not { } entry || !IsCached(entry, preference))
            {
                return null;
            }

            await cache.WriteAsync(preference.Key, new(acknowledged.Value, acknowledged.UpdatedAt, Dirty: false), cancellationToken);
            return acknowledged.Value == preference.Value ? null : new(preference.Key, acknowledged.Value, LyraPreferenceChangeOrigin.Store);
        }
        finally
        {
            cacheGate.Release();
        }
    }

    /// <summary>
    /// Whether <paramref name="preference"/> is still the one to save. Not once the opening was released (the page closed, or
    /// another user signed in): its entry stays unconfirmed where it is kept, for the user's next opening to send; a value
    /// only the closed page held is reported lost.
    /// </summary>
    private async Task<bool> IsStillToSaveAsync(PreferenceCache? cache, LyraPreference preference, CancellationToken cancellationToken)
    {
        if (cache is null)
        {
            return true;
        }

        if (await store.GetScopeAsync(cancellationToken) != cache.Scope)
        {
            return false;
        }

        var (held, cached) = await cache.ReadWhileHeldAsync(preference.Key, cancellationToken);
        if (!held && access.Stopped)
        {
            access.LogUnsentAtClose(preference.Key, cache.Kept(preference.Key), null);
        }

        return held && (cached is null || IsCached(cached, preference));
    }

    /// <summary>Whether the cached entry is exactly the preference being written.</summary>
    private static bool IsCached(PreferenceCacheEntry? entry, LyraPreference preference) =>
        entry is not null && entry.UpdatedAt == preference.UpdatedAt && entry.Value == preference.Value;

    /// <summary>
    /// Whether the store now names another scope than the cache's; null when it cannot say (logged), in
    /// which case the cache is not to be trusted for this call either. With <paramref name="wait"/> false,
    /// a store busy with another call is not asked and the user is taken as unchanged.
    /// </summary>
    internal async Task<bool?> UserChangedAsync(PreferenceCache cache, bool wait, CancellationToken cancellationToken)
    {
        try
        {
            Func<ILyraPreferenceStore, Task<string?>> ask = async current => await current.GetScopeAsync(cancellationToken);
            var scope = wait ? await access.CallAsync(ask, cancellationToken) : await access.CallIfIdleAsync(ask, cancellationToken);
            return scope is not null && scope != cache.StoreScope;
        }
        catch (ObjectDisposedException exception) when (access.Stopped)
        {
            logger.LogDebug(exception, "The page closed while the preference store gave the scope of the browser cache.");
            return null;
        }
        catch (Exception exception) when (exception is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning(exception, "The preference store could not give the scope of the browser cache; the store is used alone until it does.");
            return null;
        }
    }
}

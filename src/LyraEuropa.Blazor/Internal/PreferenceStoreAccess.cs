using Microsoft.Extensions.Logging;

namespace LyraEuropa.Blazor.Components;

/// <summary>
/// The calls of <see cref="LyraPreferences"/> to the host's <see cref="ILyraPreferenceStore"/>, one at a time
/// (the store is scoped, often over a <c>DbContext</c>, and a synchronization runs off the renderer's
/// thread while the UI writes), with the reads and writes whose failure is logged rather than thrown. Once
/// <paramref name="stopping"/> is cancelled the page is closed, and a scoped store may be disposed under a call.
/// </summary>
internal sealed class PreferenceStoreAccess(ILyraPreferenceStore store, ILogger logger, CancellationToken stopping = default)
{
    private readonly SemaphoreSlim _gate = new(1, 1);

    /// <summary>Whether the page closed: the store may already be disposed with its scope.</summary>
    internal bool Stopped => stopping.IsCancellationRequested;

    /// <summary>One call to the store, never at the same time as another.</summary>
    internal async Task<T> CallAsync<T>(Func<ILyraPreferenceStore, Task<T>> call, CancellationToken cancellationToken)
    {
        await _gate.WaitAsync(cancellationToken);
        try
        {
            return await call(store);
        }
        finally
        {
            _gate.Release();
        }
    }

    /// <summary>
    /// One call to the store when no other call is running, else none at all (null): a caller that must not
    /// wait for a busy store (a write that the cache takes at once) asks this way.
    /// </summary>
    internal async Task<T?> CallIfIdleAsync<T>(Func<ILyraPreferenceStore, Task<T>> call, CancellationToken cancellationToken)
    {
        if (!await _gate.WaitAsync(0, cancellationToken))
        {
            return default;
        }

        try
        {
            return await call(store);
        }
        finally
        {
            _gate.Release();
        }
    }

    /// <summary>The stored preference, or null when the store has none or fails (logged: the browser cache answers instead).</summary>
    internal async Task<LyraPreference?> TryGetAsync(string key, CancellationToken cancellationToken)
    {
        try
        {
            return await CallAsync(current => current.GetAsync(key, cancellationToken), cancellationToken);
        }
        catch (ObjectDisposedException exception) when (Stopped)
        {
            logger.LogDebug(exception, "The page closed while the preference {Key} was read from the store.", key);
            return null;
        }
        catch (Exception exception) when (exception is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning(exception, "The preference {Key} could not be read from the store; the browser cache answers instead.", key);
            return null;
        }
    }

    /// <summary>
    /// Saves a preference while <paramref name="stillCurrent"/>, checked under the gate, says it is still the
    /// one to save: a write that replaced it is saved after it, by its own call, so an older value is never
    /// saved over a newer one. The store's answer (the preference it holds for the key, with the date it kept);
    /// null when it was not current or the store failed (logged, according to where the value is <paramref name="kept"/>).
    /// </summary>
    internal async Task<LyraPreference?> TrySaveAsync(LyraPreference preference, PreferenceKept kept, Func<Task<bool>> stillCurrent,
        CancellationToken cancellationToken)
    {
        await _gate.WaitAsync(cancellationToken);
        try
        {
            if (!await stillCurrent())
            {
                return null;
            }

            var acknowledged = await store.SaveAsync(preference, cancellationToken);
            if (acknowledged is null || !string.Equals(acknowledged.Key, preference.Key, StringComparison.Ordinal))
            {
                // A store that breaks the contract still saved: the value written is taken as kept, as it was sent.
                logger.LogWarning("The preference store answered the write of {Key} with another preference; the value written is taken as stored with its own date.", preference.Key);
                return preference;
            }

            return acknowledged;
        }
        catch (ObjectDisposedException exception) when (Stopped)
        {
            LogUnsentAtClose(preference.Key, kept, exception);
            return null;
        }
        catch (Exception exception) when (exception is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
        {
            LogRefused(preference.Key, kept, exception);
            return null;
        }
        finally
        {
            _gate.Release();
        }
    }

    /// <summary>
    /// The page closed before the store took the write of <paramref name="key"/>: a warning when the value was nowhere but
    /// in that page, and so is lost.
    /// </summary>
    internal void LogUnsentAtClose(string key, PreferenceKept kept, Exception? exception)
    {
        switch (kept)
        {
            case PreferenceKept.Browser:
                logger.LogDebug(exception, "The page closed before the preference {Key} was written to the store; it stays in the browser and the next page sends it.", key);
                break;
            case PreferenceKept.PageMemory:
                logger.LogWarning(exception, "The page closed before the preference {Key} was written to the store; the browser refuses its storage, so the value was only in that page and is lost.", key);
                break;
            default:
                logger.LogWarning(exception, "The page closed before the preference {Key} was written to the store; with no browser cache, the value is lost.", key);
                break;
        }
    }

    private void LogRefused(string key, PreferenceKept kept, Exception exception)
    {
        switch (kept)
        {
            case PreferenceKept.Browser:
                logger.LogWarning(exception, "The preference {Key} could not be written to the store; it stays in the browser and the next synchronization writes it again.", key);
                break;
            case PreferenceKept.PageMemory:
                logger.LogWarning(exception, "The preference {Key} could not be written to the store; the browser refuses its storage, so it stays only in this page: the next synchronization writes it again, unless the page closes first.", key);
                break;
            default:
                logger.LogWarning(exception, "The preference {Key} could not be written to the store; with no browser cache, the value is not kept.", key);
                break;
        }
    }
}


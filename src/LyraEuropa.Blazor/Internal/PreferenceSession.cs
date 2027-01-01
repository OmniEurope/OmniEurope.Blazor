using System.Collections.Concurrent;
using Microsoft.JSInterop;

namespace LyraEuropa.Blazor.Components;

/// <summary>
/// One opening of the browser cache of <see cref="Components.LyraPreferences"/>: its <see cref="PreferenceCache"/>
/// and everything started for it (the script module, the watcher of the tab's visibility and of the other tabs'
/// writes, the periodic synchronization timer). It owns what it started and releases exactly that, so an
/// opening replaced by a change of user (<see cref="Components.LyraPreferences.ResetUserAsync"/>) never leaks
/// into, nor releases, the opening that follows it.
/// </summary>
internal sealed class PreferenceSession(IJSObjectReference module, string scope, bool visitor = false, bool mirrorToVisitor = false,
    ConcurrentDictionary<string, bool>? pageOnly = null)
{
    private DotNetObjectReference<PreferenceInteropBridge>? _bridge;
    private int _watcher;
    private ITimer? _timer;
    private readonly Lock _mergeGate = new();
    private Task? _merged;

    /// <summary>The cache of the scope this opening was made for.</summary>
    internal PreferenceCache Cache { get; } = visitor
        ? new(module, PreferenceCache.VisitorScope, isVisitor: true, pageOnly: pageOnly)
        : new(module, scope, mirror: mirrorToVisitor ? new PreferenceCache(module, PreferenceCache.VisitorScope, isVisitor: true, pageOnly: pageOnly) : null, pageOnly: pageOnly);

    /// <summary>
    /// Runs <paramref name="merge"/> (the merge of the visitor's preferences into this opening's account,
    /// <see cref="Components.LyraSignedOutPreferences.Browser"/>) for the first caller, and makes every other wait for it. A merge
    /// that reports failure (false) is forgotten, so the next caller runs it again.
    /// </summary>
    internal async Task MergedAsync(Func<Task<bool>> merge, CancellationToken cancellationToken)
    {
        TaskCompletionSource? mine = null;
        Task merged;
        lock (_mergeGate)
        {
            if (_merged is null)
            {
                mine = new(TaskCreationOptions.RunContinuationsAsynchronously);
                _merged = mine.Task;
            }

            merged = _merged;
        }

        if (mine is null)
        {
            await merged.WaitAsync(cancellationToken);
            return;
        }

        var done = false;
        try
        {
            done = await merge();
        }
        finally
        {
            if (!done)
            {
                lock (_mergeGate)
                {
                    _merged = null;
                }
            }

            mine.SetResult();
        }
    }

    /// <summary>Starts the script's watch of the scope; the bridge is released again when the watch fails.</summary>
    internal async Task WatchAsync(PreferenceInteropBridge bridge, CancellationToken cancellationToken)
    {
        var reference = DotNetObjectReference.Create(bridge);
        try
        {
            _watcher = await module.InvokeAsync<int>("watch", cancellationToken, reference, Cache.Prefix);
        }
        catch
        {
            reference.Dispose();
            throw;
        }

        _bridge = reference;
    }

    /// <summary>Keeps the periodic synchronization timer, stopped with the session.</summary>
    internal void Schedule(ITimer timer) => _timer = timer;

    /// <summary>Waits for an opening to end, however it ends; a caller's cancellation is the only exception raised.</summary>
    internal static async Task EndedAsync(Task<PreferenceSession?>? opening, CancellationToken cancellationToken)
    {
        if (opening is null || opening.IsCompleted)
        {
            return;
        }

        // Only the end is awaited, not the outcome: a failed opening released what it had started, published nothing,
        // and raised its failure to the calls that awaited it (LyraPreferences.OpenAsync). Task.WhenAny never raises the
        // outcome of the task it returns, so nothing is caught and nothing is suppressed here.
        using var waiting = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        var cancelled = Task.Delay(Timeout.Infinite, waiting.Token);
        if (await Task.WhenAny(opening, cancelled) == cancelled)
        {
            // The caller cancelled before the opening ended: its cancellation is raised.
            cancellationToken.ThrowIfCancellationRequested();
        }

        // The opening ended first: the delay is released rather than left registered on the caller's token.
        await waiting.CancelAsync();
    }

    /// <summary>Stops the synchronization of an opening and releases its script and its listeners.</summary>
    internal static async Task ReleaseAsync(Task<PreferenceSession?>? opening)
    {
        if (opening is null)
        {
            return;
        }

        PreferenceSession? session;
        try
        {
            session = await opening;
        }
        catch (Exception)
        {
            // A failed or cancelled opening released what it had started, and published nothing.
            return;
        }

        if (session is not null)
        {
            await session.ReleaseAsync();
        }
    }

    /// <summary>Stops the timer, the watch and the listeners, and releases the script module.</summary>
    internal async Task ReleaseAsync()
    {
        // Marked before the module goes: a reader still on this cache knows why its next call fails.
        Cache.MarkReleased();
        _timer?.Dispose();
        _timer = null;
        var watcher = _watcher;
        _watcher = 0;
        // A lost circuit ends the call here: the circuit is already gone, and the listeners with it.
        _ = await ScriptCall.ReleaseAsync(async () =>
        {
            if (watcher != 0)
            {
                await module.InvokeVoidAsync("unwatch", watcher);
            }

            await module.DisposeAsync();
        });

        _bridge?.Dispose();
        _bridge = null;
    }
}

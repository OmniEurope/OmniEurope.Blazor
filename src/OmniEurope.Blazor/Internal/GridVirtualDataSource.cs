
namespace OmniEurope.Blazor.Components;

/// <summary>
/// Sparse item cache for a virtualized grid backed by a remote loader. Rows are fetched in
/// fixed-size blocks around the viewport, stale responses are discarded, and blocks far from the
/// viewport are evicted so an endless scroll cannot grow the cache without bound. Not thread-safe: the
/// grid calls it from the renderer's dispatcher, which runs its continuations one at a time.
/// </summary>
internal sealed class GridVirtualDataSource<TItem> : IAsyncDisposable
{
    private const int MaxCachedBlocks = 24;

    private readonly Dictionary<int, TItem> _items = [];
    private readonly HashSet<int> _loadedBlocks = [];
    // Blocks asked of the loader and not answered yet, of the current generation. A window asked again
    // while its block is on its way (the render the loading bar causes, the window sync after it) waits
    // for that answer instead of sending the same request a second time.
    private readonly Dictionary<int, InFlightBlock> _inFlight = [];
    private CancellationTokenSource? _cancellation;
    private int _generation;
    private int _refreshGeneration;
    private int _activeCalls;
    private int _wantedFirst;
    private int _wantedLast = -1;

    internal int TotalCount { get; private set; }

    internal bool Loading { get; private set; }

    internal Exception? Error { get; private set; }

    internal bool HasLoaded { get; private set; }

    internal int CachedItemCount => _items.Count;

    /// <summary>
    /// Changes every time rows enter or leave the cache (a block loaded, a block evicted, a refresh, a reset):
    /// <see cref="CachedItems"/> keeps its identity and can keep its count while a block replaces another.
    /// </summary>
    internal int CacheVersion { get; private set; }

    internal bool TryGet(int index, out TItem item) => _items.TryGetValue(index, out item!);

    internal void Reset()
    {
        _generation++;
        _cancellation?.Cancel();
        _cancellation?.Dispose();
        _cancellation = null;
        _items.Clear();
        CacheVersion++;
        _loadedBlocks.Clear();
        _inFlight.Clear();
        _activeCalls = 0;
        _wantedFirst = 0;
        _wantedLast = -1;
        TotalCount = 0;
        Loading = false;
        Error = null;
        HasLoaded = false;
    }

    /// <summary>
    /// Loads every block covering <paramref name="start"/>..<paramref name="start"/> + <paramref name="count"/>
    /// that is not cached yet. Returns <c>true</c> when the cache changed and the grid must re-render.
    /// A block still loading for an earlier window that this window no longer covers is cancelled (its
    /// token is signalled and its answer dropped), and blocks are fetched one after the other, so a fast
    /// scroll keeps at most the blocks of the latest window in flight.
    /// </summary>
    internal async Task<bool> EnsureRangeAsync(
        int start,
        int count,
        int blockSize,
        Func<int, int, CancellationToken, Task<OmniDataGridResult<TItem>>> loader)
    {
        var (size, firstBlock, lastBlock) = BlockRange(start, count, blockSize);
        _wantedFirst = firstBlock;
        _wantedLast = lastBlock;
        CancelOutside(firstBlock, lastBlock);
        var missing = Enumerable.Range(firstBlock, lastBlock - firstBlock + 1)
            .Where(block => !_loadedBlocks.Contains(block))
            .ToArray();
        if (missing.Length == 0)
        {
            return false;
        }

        var token = GenerationToken();
        var generation = _generation;
        _activeCalls++;
        Loading = true;
        Error = null;
        var changed = false;
        try
        {
            foreach (var block in missing)
            {
                // A newer window moved on while the previous block was loading: stop asking for blocks
                // nobody looks at any more.
                if (block < _wantedFirst || block > _wantedLast)
                {
                    return changed;
                }

                // A call stopped by its token (a reset, or the grid leaving the page) stores nothing more.
                var (completed, result) = await CancellableOperation.RunAsync(
                    cancel => AwaitBlockAsync(block, size, loader, cancel, generation), token);
                if (!completed || result is null)
                {
                    return changed;
                }

                Store(block, size, result);
                changed = true;
            }

            Evict(firstBlock, lastBlock, size);
        }
        catch (Exception exception)
        {
            if (generation == _generation)
            {
                Error = exception;
                changed = true;
            }
        }
        finally
        {
            if (generation == _generation)
            {
                _activeCalls--;
                Loading = _activeCalls > 0;
            }
        }

        return changed;
    }

    /// <summary>
    /// Awaits the request of one block, starting it when no request is in flight for it. Null when the
    /// answer must be dropped: the block left the window and was cancelled, a reset or a newer query
    /// superseded this call, or its token was cancelled.
    /// </summary>
    private async Task<OmniDataGridResult<TItem>?> AwaitBlockAsync(
        int block,
        int size,
        Func<int, int, CancellationToken, Task<OmniDataGridResult<TItem>>> loader,
        CancellationToken token,
        int generation)
    {
        if (!_inFlight.TryGetValue(block, out var entry))
        {
            entry = InFlightBlock.Start(loader, block * size, size, token);
            _inFlight[block] = entry;
        }

        OmniDataGridResult<TItem> result;
        try
        {
            result = await entry.Request.WaitAsync(entry.Token);
        }
        catch (OperationCanceledException) when (entry.Token.IsCancellationRequested && !token.IsCancellationRequested)
        {
            // The block left the window and was cancelled: not an error, nothing to keep.
            return null;
        }
        finally
        {
            // Only this generation owns the entry: a reset cleared it, and a newer query may
            // already have put its own request for the same block there.
            if (generation == _generation && _inFlight.TryGetValue(block, out var current) && ReferenceEquals(current, entry))
            {
                _inFlight.Remove(block);
                entry.Release();
            }
        }

        return generation != _generation || token.IsCancellationRequested || entry.Token.IsCancellationRequested ? null : result;
    }

    // The block size (at least one row) and the first and last blocks covering start..start + count.
    private static (int Size, int First, int Last) BlockRange(int start, int count, int blockSize)
    {
        var size = Math.Max(1, blockSize);
        return (size, Math.Max(0, start) / size, Math.Max(0, start + Math.Max(1, count) - 1) / size);
    }

    // The token of the current generation, created on first use; a reset cancels it.
    private CancellationToken GenerationToken()
    {
        _cancellation ??= new CancellationTokenSource();
        return _cancellation.Token;
    }

    private void Store(int block, int size, OmniDataGridResult<TItem> result)
    {
        TotalCount = result.TotalCount;
        HasLoaded = true;
        _loadedBlocks.Add(block);
        CacheVersion++;
        for (var offset = 0; offset < result.Items.Count; offset++)
        {
            _items[(block * size) + offset] = result.Items[offset];
        }
    }

    private void CancelOutside(int firstBlock, int lastBlock)
    {
        foreach (var (block, entry) in _inFlight.ToArray())
        {
            if (block >= firstBlock && block <= lastBlock)
            {
                continue;
            }

            _inFlight.Remove(block);
            entry.Cancel();
        }
    }

    // A block asked of the loader, with its own cancellation (linked to the generation's) so it can be
    // dropped alone when it leaves the window.
    private sealed class InFlightBlock
    {
        private readonly CancellationTokenSource _source;

        private InFlightBlock(CancellationTokenSource source, Task<OmniDataGridResult<TItem>> request)
        {
            _source = source;
            Token = source.Token;
            Request = request;
        }

        internal Task<OmniDataGridResult<TItem>> Request { get; }

        internal CancellationToken Token { get; }

        internal static InFlightBlock Start(
            Func<int, int, CancellationToken, Task<OmniDataGridResult<TItem>>> loader,
            int skip,
            int take,
            CancellationToken generation)
        {
            var source = CancellationTokenSource.CreateLinkedTokenSource(generation);
            try
            {
                return new InFlightBlock(source, loader(skip, take, source.Token));
            }
            catch
            {
                source.Dispose();
                throw;
            }
        }

        internal void Cancel()
        {
            _source.Cancel();
            _source.Dispose();
        }

        internal void Release() => _source.Dispose();
    }

    /// <summary>The rows held right now, whatever their block.</summary>
    internal IEnumerable<TItem> CachedItems => _items.Values;

    /// <summary>
    /// Fetches again the blocks covering <paramref name="start"/>..<paramref name="start"/> +
    /// <paramref name="count"/> without leaving the rows held: no loading state while it runs, and
    /// the cache is swapped for the fresh blocks only once they are all in. A reset or a newer
    /// query during the fetch wins, and so does a later refresh: the fetched rows are then dropped.
    /// Returns <c>true</c> when the cache changed.
    /// </summary>
    internal async Task<bool> RefreshAsync(
        int start,
        int count,
        int blockSize,
        Func<int, int, CancellationToken, Task<OmniDataGridResult<TItem>>> loader)
    {
        var (size, firstBlock, lastBlock) = BlockRange(start, count, blockSize);
        var token = GenerationToken();
        var generation = _generation;
        var refresh = ++_refreshGeneration;
        var fresh = new Dictionary<int, TItem>();
        var total = TotalCount;
        try
        {
            for (var block = firstBlock; block <= lastBlock; block++)
            {
                var result = await loader(block * size, size, token).WaitAsync(token);
                if (generation != _generation || refresh != _refreshGeneration || token.IsCancellationRequested)
                {
                    return false;
                }

                total = result.TotalCount;
                for (var offset = 0; offset < result.Items.Count; offset++)
                {
                    fresh[(block * size) + offset] = result.Items[offset];
                }
            }
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
            return false;
        }
        catch (Exception exception)
        {
            if (generation != _generation || refresh != _refreshGeneration)
            {
                return false;
            }

            Error = exception;
            return true;
        }

        _items.Clear();
        CacheVersion++;
        _loadedBlocks.Clear();
        foreach (var (index, item) in fresh)
        {
            _items[index] = item;
        }

        for (var block = firstBlock; block <= lastBlock; block++)
        {
            _loadedBlocks.Add(block);
        }

        TotalCount = total;
        HasLoaded = true;
        Error = null;
        return true;
    }

    private void Evict(int firstBlock, int lastBlock, int size)
    {
        if (_loadedBlocks.Count <= MaxCachedBlocks)
        {
            return;
        }

        var center = (firstBlock + lastBlock) / 2;
        var stale = _loadedBlocks
            .OrderByDescending(block => Math.Abs(block - center))
            .Take(_loadedBlocks.Count - MaxCachedBlocks)
            .Where(block => block < firstBlock || block > lastBlock)
            .ToArray();
        foreach (var block in stale)
        {
            _loadedBlocks.Remove(block);
            CacheVersion++;
            for (var offset = 0; offset < size; offset++)
            {
                _items.Remove((block * size) + offset);
            }
        }
    }

    public ValueTask DisposeAsync()
    {
        Reset();
        return ValueTask.CompletedTask;
    }
}

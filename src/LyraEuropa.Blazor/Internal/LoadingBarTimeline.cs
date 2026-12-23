namespace LyraEuropa.Blazor.Components;

/// <summary>
/// When a loading bar is drawn, the one of the page (<see cref="LyraLoadingBar"/>) and the one of a grid
/// (<see cref="LyraDataGrid{TItem}"/>) alike: not before a load has lasted for the delay, so a quick one never shows it,
/// then for the length of its finish at the least, so it never blinks. Runs on the renderer's thread without an await
/// between a decision and its effect.
/// </summary>
/// <param name="loading">Whether a load is running, read each time it matters.</param>
/// <param name="delay">How long a load runs before the bar is drawn.</param>
/// <param name="clock">The clock of the host, so a test or a host with its own clock decides when a wait ends.</param>
/// <param name="dispatch">Runs the end of a wait on the renderer's thread.</param>
/// <param name="changed">Called there when the end of a wait changed what is drawn, never from <see cref="Follow"/>.</param>
internal sealed class LoadingBarTimeline(Func<bool> loading, Func<TimeSpan> delay, Func<TimeProvider> clock, Func<Action, Task> dispatch, Action changed) : IDisposable
{
    internal static readonly TimeSpan DefaultDelay = TimeSpan.FromMilliseconds(400);

    /// <summary>
    /// How long the bar stays once the load is over: the 700 ms it takes to reach the end, which an
    /// instant jump made look like no ending at all, then the 250 ms of its fade. Kept in step with the
    /// stylesheet's lyra-loading-bar--done timings.
    /// </summary>
    internal static readonly TimeSpan FinishDuration = TimeSpan.FromMilliseconds(1000);

    /// <summary>
    /// The longest pause between two loads that still count as one: a page that awaits its calls one by one ends
    /// a load and starts the next in the same breath, and the reader waits for the whole.
    /// </summary>
    private static readonly TimeSpan JoinedPause = TimeSpan.FromMilliseconds(50);

    private bool _disposed;
    private bool _loading;
    private DateTimeOffset _startedAt;
    private DateTimeOffset _endedAt = DateTimeOffset.MinValue;
    private CancellationTokenSource? _delay;
    private CancellationTokenSource? _finish;

    /// <summary>Whether the bar is drawn: from the end of the delay to the end of the short finish after the load.</summary>
    internal bool Shown { get; private set; }

    /// <summary>
    /// Whether the bar drawn is running to its end. Removing it the moment the load ended cut a filling bar wherever it
    /// had got to, two thirds of the way on a short load, which read as an interrupted load rather than a finished one.
    /// </summary>
    internal bool Finishing { get; private set; }

    /// <summary>Whether the bar drawn reports a load that is still running.</summary>
    internal bool Active => Shown && !Finishing;

    /// <summary>
    /// Brings the bar in line with the load as it is now, whatever was announced and in whatever order.
    /// </summary>
    /// <returns>Whether what is drawn changed.</returns>
    internal bool Follow()
    {
        if (_disposed || loading() == _loading)
        {
            return false;
        }

        _loading = !_loading;
        var now = clock().GetUtcNow();
        if (!_loading)
        {
            _endedAt = now;
            Cancel(ref _delay);
            if (!Active)
            {
                return false;
            }

            Finishing = true;
            _ = AfterAsync(FinishDuration, Restart(ref _finish), Remove);
            return true;
        }

        // Either way round, so a clock set back during the pause starts a new count.
        if ((now - _endedAt).Duration() > JoinedPause)
        {
            _startedAt = now;
        }

        // A finish in progress goes on meanwhile: only a load that outlasts the delay takes the bar back.
        var left = delay() - (now - _startedAt);
        if (left > TimeSpan.Zero)
        {
            _ = AfterAsync(left, Restart(ref _delay), Show);
            return false;
        }

        Show();
        return true;
    }

    private void Show()
    {
        Cancel(ref _finish);
        Finishing = false;
        Shown = true;
    }

    private void Remove()
    {
        Finishing = false;
        Shown = false;
    }

    // A wait that is cancelled, the one of every quick load, ends off the renderer and leaves it alone.
    private async Task AfterAsync(TimeSpan duration, CancellationToken cancellation, Action effect)
    {
        await Task.Delay(duration, clock(), cancellation).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        if (!cancellation.IsCancellationRequested)
        {
            await dispatch(() => End(cancellation, effect));
        }
    }

    // A busy renderer runs the end of the wait late: cancelling one that has already elapsed does nothing, so its token is
    // read again here, after Follow has caught up with a load that began or ended meanwhile.
    private void End(CancellationToken cancellation, Action effect)
    {
        var redraw = Follow();
        if (!cancellation.IsCancellationRequested)
        {
            effect();
            redraw = true;
        }

        if (redraw)
        {
            changed();
        }
    }

    private static CancellationToken Restart(ref CancellationTokenSource? source)
    {
        Cancel(ref source);
        source = new CancellationTokenSource();
        return source.Token;
    }

    private static void Cancel(ref CancellationTokenSource? source)
    {
        source?.Cancel();
        source?.Dispose();
        source = null;
    }

    /// <summary>Cancels a delay or a finish in progress; nothing is drawn afterwards.</summary>
    public void Dispose()
    {
        _disposed = true;
        Remove();
        Cancel(ref _delay);
        Cancel(ref _finish);
    }
}
